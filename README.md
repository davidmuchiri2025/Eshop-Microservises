# Eshop-Microservises

## Running with Aspire

`src/AppHost` orchestrates the infrastructure (PostgreSQL, Redis, RabbitMQ, SQL Server) and the services from one dashboard.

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

The AppHost starts Auth, Catalog, Basket, Discount, and Ordering together with PostgreSQL, Redis, RabbitMQ and SQL Server. Connection strings and service endpoints are injected by Aspire, so no manual port/credential setup is needed.

Auth, Catalog, Basket and Ordering expose interactive Swagger UI at `/swagger` on their Aspire-assigned endpoints (and OpenAPI JSON at `/swagger/v1/swagger.json`). Discount is a gRPC-only service and has no Swagger UI.

## Authentication and authorization

Authentication is handled by a new **Auth.API** service using ASP.NET Core Identity + JWT bearer tokens.

### Roles

- `Customer` - can register, sign in, manage their own basket, and view their own orders.
- `Admin` - can manage catalog products and view/manage orders.

### Key endpoints

- `POST /auth/register` - creates a `Customer` account and returns a JWT.
- `POST /auth/login` - returns a JWT for a customer or admin.
- `GET /auth/me` - returns the current authenticated user.

Catalog:

- `GET /products*` - public.
- `POST/PUT/DELETE /products*` - `Admin` only.

Basket (identity comes from the JWT; client-supplied user IDs are ignored):

- `GET /basket` - `Customer`
- `POST /basket` - `Customer`
- `DELETE /basket` - `Customer`
- `POST /basket/checkout` - `Customer`, publishes checkout with the authenticated user id / customer id.

Ordering:

- `GET /orders` - `Admin`
- `GET /orders/customer/me` - `Customer`
- `GET /orders/{orderName}` - `Admin`
- `POST/PUT /orders` and `DELETE /orders/{id}` - `Admin`

### JWT and seed configuration

All services share the same JWT settings. In development, defaults are provided in `appsettings.json`; replace them for real environments.

- `Jwt__Issuer`
- `Jwt__Audience`
- `Jwt__SecretKey` (minimum 32 characters; keep secret)
- `Jwt__AccessTokenMinutes`

Auth.API seeds roles and an admin user at startup:

- `AuthSeed__Admin__Email`
- `AuthSeed__Admin__Password`

When running through Aspire, pass the secret/configured parameters through the AppHost (or user-secrets/environment) instead of committing real values.

### Swagger usage

1. Register or login through Auth.API `/auth/login`.
2. Copy `accessToken` from the response.
3. In Catalog/Basket/Ordering Swagger, click **Authorize** and paste the token (without `Bearer `).
4. Call protected endpoints. You should get `401` without a token and `403` with the wrong role.
