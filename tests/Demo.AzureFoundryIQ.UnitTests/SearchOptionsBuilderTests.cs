using Demo.AzureFoundryIQ.Search.Services;

namespace Demo.AzureFoundryIQ.UnitTests;

public sealed class SearchOptionsBuilderTests
{
    [Fact]
    public void Build_UsesMatchAllStar_WhenNoTermIsProvided()
    {
        var builder = new SearchOptionsBuilder();
        var query = builder.Build(null, true);

        Assert.Equal("*", query.SearchText);
        Assert.Contains("\"search\": \"*\"", query.QueryJson);
    }

    [Fact]
    public void Build_UsesProvidedTerm_WhenTermIsProvided()
    {
        var builder = new SearchOptionsBuilder();
        var query = builder.Build("amsterdam", true);

        Assert.Equal("amsterdam", query.SearchText);
    }

    [Fact]
    public void Build_RestrictsToNonPiiFields_WhenIncludePiiFalse()
    {
        var builder = new SearchOptionsBuilder();
        var query = builder.Build("amsterdam", false);

        Assert.NotEmpty(query.Options.Select);
        Assert.DoesNotContain("occupancies/occupants/email", query.Options.Select);
        Assert.DoesNotContain("occupancies/occupants/phoneNumber", query.Options.Select);
        Assert.DoesNotContain("occupancies/occupants/governmentId", query.Options.Select);
        Assert.Contains("occupancies/occupants/firstName", query.Options.Select);
    }

    [Fact]
    public void Build_ReturnsAllFields_WhenIncludePiiTrue()
    {
        var builder = new SearchOptionsBuilder();
        var query = builder.Build("amsterdam", true);

        // No source filtering applied -> all fields (including PII) are returned.
        Assert.Empty(query.Options.Select);
        Assert.Contains("\"select\": \"*\"", query.QueryJson);
    }

    [Fact]
    public void Build_SearchesAcrossOccupantNameFields()
    {
        var builder = new SearchOptionsBuilder();
        var query = builder.Build("lotte", true);

        Assert.Contains("occupancies/occupants/firstName", query.Options.SearchFields);
        Assert.Contains("occupancies/occupants/lastName", query.Options.SearchFields);
    }
}
