# Eshop-Microservises

## Running with Aspire

`src/AppHost` orchestrates the infrastructure (PostgreSQL, Redis, RabbitMQ) and the services from one dashboard.

Prerequisites:

- .NET SDK 10+ and the .NET 8 runtime (the services target `net8.0`)
- Aspire CLI 17+ (`dotnet tool install -g Aspire.Cli`)
- Docker or Podman for the container resources

Run:

```bash
# From the repository root:
dotnet run --project src/AppHost/AppHost.csproj

# Or, with the Aspire CLI on PATH:
cd src && aspire run
```

The AppHost starts all four services (Catalog, Basket, Discount, Ordering) together with PostgreSQL, Redis, RabbitMQ and SQL Server. Connection strings and service endpoints are injected by Aspire, so no manual port/credential setup is needed.

Catalog, Basket and Ordering expose interactive Swagger UI at `/swagger` on their Aspire-assigned endpoints (and OpenAPI JSON at `/swagger/v1/swagger.json`). Discount is a gRPC-only service and has no Swagger UI.
