# Copilot instructions for Azure AI Search rental demo

- Keep the demo architecture as **Blazor -> BFF API -> PostgreSQL + RabbitMQ + Sync Worker -> Azure AI Search**.
- Treat PostgreSQL as source of truth; never write business data directly to Azure AI Search from the UI.
- Keep PII masking behavior visible in the query pipeline (`includePii` controls source/Select field projection).
- Prefer synthetic data in `data/rentals.json`; avoid introducing real personal data.
- Preserve Serilog query logging in search-related code so the executed query JSON stays demo-visible.
- Keep worker processing single-stream and ordered unless explicitly asked to change scaling behavior.
