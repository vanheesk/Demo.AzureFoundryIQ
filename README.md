# Demo.AzureFoundryIQ

This repository aims to provide a comparison between using Elasticsearch as a search-engine vs. using Azure Foundry IQ (previously known as Azure AI Search) without using Semantic Ranker.

End-to-end rental-house demo using **.NET 10**, **Blazor WebAssembly**, **BFF API**, **PostgreSQL (EF Core)**, **RabbitMQ + MassTransit**, and **Azure AI Search** with blue/green indexing.

## Architecture

`Blazor Web -> BFF API -> Postgres (source of truth)`  
`BFF API -> RabbitMQ -> Sync Worker -> Azure AI Search (search index)`

## Features

- File-based seed data (`data/rentals.json`) with synthetic PII fields.
- Search scenarios:
  - query returning full data (`includePii=true`)
  - query excluding PII (`includePii=false`) via Azure AI Search `Select` (source) field projection
- Full sync trigger (`POST /api/sync/full`) with alias-based blue/green reindex.
- Serilog logging including the executed Azure AI Search query JSON.
- Unit tests (xUnit + NSubstitute) and an integration test that targets a real Azure AI Search service (skipped automatically when not configured).

## Prerequisites

Azure AI Search is a cloud service, so it is **not** part of `docker-compose`. Provision an
Azure AI Search instance and provide its connection details via environment variables:

```powershell
$env:AZURE_FOUNDRYIQ_ADMIN_KEY = "<your-admin-api-key>"
# Optional: only needed for the integration test
$env:AZURE_FOUNDRYIQ_ENDPOINT  = "https://afiq-dev-es.search.windows.net"
```

The endpoint used by the apps defaults to `https://afiq-dev-es.search.windows.net`
(configurable via `AzureSearch:Endpoint`). The admin key is read from
`AzureSearch:ApiKey` or, preferably, the `AZURE_FOUNDRYIQ_ADMIN_KEY` environment variable.

## Run with Docker

```powershell
$env:AZURE_FOUNDRYIQ_ADMIN_KEY = "<your-admin-api-key>"
docker compose up --build
```

Services:

- Web UI: http://localhost:8080
- BFF API: http://localhost:8081
- RabbitMQ Management: http://localhost:15672 (guest/guest)
- Azure AI Search: cloud-hosted (see Prerequisites)

## Useful demo calls

```powershell
curl "http://localhost:8081/api/search?includePii=true"
curl "http://localhost:8081/api/search?includePii=false"
curl -X POST "http://localhost:8081/api/sync/full"
```

## Test

```powershell
dotnet test Demo.AzureFoundryIQ.slnx
```

The integration test requires `AZURE_FOUNDRYIQ_ENDPOINT` and `AZURE_FOUNDRYIQ_ADMIN_KEY`
to be set; otherwise it is skipped.

