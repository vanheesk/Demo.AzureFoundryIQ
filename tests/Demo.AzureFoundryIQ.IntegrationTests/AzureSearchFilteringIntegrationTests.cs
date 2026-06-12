using System.Diagnostics;
using System.Text.Json;
using Azure;
using Azure.Core.Serialization;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Demo.AzureFoundryIQ.Domain.Entities;
using Demo.AzureFoundryIQ.Infrastructure.Persistence;
using Demo.AzureFoundryIQ.Search.Models;
using Demo.AzureFoundryIQ.Search.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Demo.AzureFoundryIQ.IntegrationTests;

/// <summary>
/// Exercises PII source-filtering end-to-end against a real Azure AI Search service.
/// Azure AI Search is a cloud service (there is no local container), so the test
/// skips automatically when the endpoint/admin key are not configured via the
/// AZURE_FOUNDRYIQ_ENDPOINT and AZURE_FOUNDRYIQ_ADMIN_KEY environment variables.
/// Postgres (the source of truth) still runs in a disposable Docker container.
/// </summary>
public sealed class AzureSearchFilteringIntegrationTests : IAsyncLifetime
{
    private readonly string _postgresContainerName = $"rental-demo-pg-{Guid.NewGuid():N}";
    private const int PostgresPort = 55432;

    // Unique per run so concurrent/repeat runs never collide on a shared service.
    private readonly string _indexPrefix = $"rental-houses-int-{Guid.NewGuid():N}".ToLowerInvariant();

    private static string? Endpoint =>
        Environment.GetEnvironmentVariable("AZURE_FOUNDRYIQ_ENDPOINT");

    private static string? AdminKey =>
        Environment.GetEnvironmentVariable("AZURE_FOUNDRYIQ_ADMIN_KEY");

    private static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Endpoint) && !string.IsNullOrWhiteSpace(AdminKey);

    public async Task InitializeAsync()
    {
        if (!IsConfigured)
        {
            return;
        }

        RunDocker($"run -d --name {_postgresContainerName} -e POSTGRES_DB=rental_demo_test -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres -p {PostgresPort}:5432 postgres:16");
        await WaitForPostgresAsync();
    }

    public Task DisposeAsync()
    {
        if (IsConfigured)
        {
            TryRunDocker($"rm -f {_postgresContainerName}");
        }

        return Task.CompletedTask;
    }

    [Fact]
    public async Task Search_WhenPiiIsExcluded_RemovesSensitiveFields()
    {
        if (!IsConfigured)
        {
            // Azure AI Search not configured; skip without failing the suite.
            return;
        }

        var dbOptions = new DbContextOptionsBuilder<RentalDbContext>()
            .UseNpgsql(GetPostgresConnectionString())
            .Options;

        await using var dbContext = new RentalDbContext(dbOptions);
        await dbContext.Database.EnsureCreatedAsync();

        var rental = new RentalHouse
        {
            Id = Guid.NewGuid(),
            ListingCode = "INT-001",
            Street = "Teststraat 1",
            City = "Utrecht",
            PostalCode = "3511AA",
            Country = "Netherlands",
            MonthlyRent = 1800,
            Bedrooms = 2,
            AllowsPets = true,
            AvailableFrom = new DateOnly(2026, 7, 1),
            Occupancies =
            [
                new Occupancy
                {
                    Id = Guid.NewGuid(),
                    StartDate = new DateOnly(2026, 1, 1),
                    Occupants =
                    [
                        new Occupant
                        {
                            Id = Guid.NewGuid(),
                            FirstName = "Integration",
                            LastName = "Tenant",
                            Email = "integration.tenant@example-rentals.demo",
                            PhoneNumber = "+31-6-00001111",
                            GovernmentId = "NL-BSN-000111222"
                        }
                    ]
                }
            ]
        };

        dbContext.RentalHouses.Add(rental);
        await dbContext.SaveChangesAsync();

        var options = Options.Create(new AzureSearchOptions
        {
            Endpoint = Endpoint!,
            ApiKey = AdminKey!,
            IndexPrefix = _indexPrefix,
            ActiveAlias = $"{_indexPrefix}-active"
        });

        var clientOptions = new SearchClientOptions
        {
            Serializer = new JsonObjectSerializer(new JsonSerializerOptions(JsonSerializerDefaults.Web))
        };

        var indexClient = new SearchIndexClient(
            new Uri(Endpoint!),
            new AzureKeyCredential(AdminKey!),
            clientOptions);

        var service = new RentalSearchService(
            indexClient,
            new SearchOptionsBuilder(),
            options,
            NullLogger<RentalSearchService>.Instance);

        try
        {
            await service.FullReindexAsync([rental.ToDocument()], CancellationToken.None);

            // Azure AI Search indexing is near-real-time but not synchronous.
            await WaitForDocumentAsync(service);

            var withPii = await service.SearchAsync("Integration", true, CancellationToken.None);
            var withoutPii = await service.SearchAsync("Integration", false, CancellationToken.None);

            Assert.NotEmpty(withPii.Results);
            Assert.NotNull(withPii.Results[0].Occupancies[0].Occupants[0].Email);
            Assert.Null(withoutPii.Results[0].Occupancies[0].Occupants[0].Email);
            Assert.Null(withoutPii.Results[0].Occupancies[0].Occupants[0].GovernmentId);
        }
        finally
        {
            await CleanupIndexesAsync(indexClient, options.Value);
        }
    }

    private static async Task WaitForDocumentAsync(RentalSearchService service)
    {
        for (var i = 0; i < 30; i++)
        {
            var response = await service.SearchAsync("Integration", true, CancellationToken.None);
            if (response.Results.Count > 0)
            {
                return;
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException("Document did not become searchable in Azure AI Search.");
    }

    private static async Task CleanupIndexesAsync(SearchIndexClient indexClient, AzureSearchOptions options)
    {
        await TryDeleteAliasAsync(indexClient, options.ActiveAlias);
        await TryDeleteIndexAsync(indexClient, $"{options.IndexPrefix}-blue");
        await TryDeleteIndexAsync(indexClient, $"{options.IndexPrefix}-green");
    }

    private static async Task TryDeleteAliasAsync(SearchIndexClient indexClient, string alias)
    {
        try
        {
            await indexClient.DeleteAliasAsync(alias, cancellationToken: CancellationToken.None);
        }
        catch (RequestFailedException)
        {
        }
    }

    private static async Task TryDeleteIndexAsync(SearchIndexClient indexClient, string indexName)
    {
        try
        {
            await indexClient.DeleteIndexAsync(indexName, CancellationToken.None);
        }
        catch (RequestFailedException)
        {
        }
    }

    private static void RunDocker(string arguments)
    {
        var (exitCode, output, error) = ExecuteDocker(arguments);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Docker command failed: docker {arguments}{Environment.NewLine}{output}{Environment.NewLine}{error}");
        }
    }

    private static void TryRunDocker(string arguments)
    {
        ExecuteDocker(arguments);
    }

    private static (int ExitCode, string Output, string Error) ExecuteDocker(string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo("docker", arguments)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        }) ?? throw new InvalidOperationException("Could not start docker process.");

        process.WaitForExit();
        return (process.ExitCode, process.StandardOutput.ReadToEnd(), process.StandardError.ReadToEnd());
    }

    private static async Task WaitForPostgresAsync()
    {
        for (var i = 0; i < 90; i++)
        {
            try
            {
                await using var connection = new NpgsqlConnection(GetPostgresConnectionString());
                await connection.OpenAsync();
                return;
            }
            catch
            {
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException("Postgres container did not become ready.");
    }

    private static string GetPostgresConnectionString() =>
        $"Host=localhost;Port={PostgresPort};Database=rental_demo_test;Username=postgres;Password=postgres";
}
