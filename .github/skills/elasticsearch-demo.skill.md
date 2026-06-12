---
name: azure-ai-search-demo
description: Implement and maintain the rental Azure AI Search demo architecture.
---

## Skill goals

- Build features that span Blazor, BFF, Postgres, RabbitMQ, worker sync, and Azure AI Search.
- Keep blue/green alias swapping intact for full reindex operations.
- Keep query visibility high (log executed query JSON with Serilog).

## Checklist

1. Update domain + EF model if shape changes.
2. Update search document mapping and query builder.
3. Ensure PII include/exclude behavior remains demonstrable.
4. Update unit + integration tests.
5. Keep docker-compose runnable locally.
