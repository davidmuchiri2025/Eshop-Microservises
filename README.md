# Eshop-Microservises

A single-vendor Kenyan e-commerce MVP built with .NET microservices, Aspire, YARP, PostgreSQL/SQL Server, RabbitMQ, and Angular.

## What is included

| Area | Project | Notes |
| --- | --- | --- |
| Orchestration | `src/AppHost` | Aspire orchestrates infrastructure and services |
| API gateway | `src/Gateway` | YARP, CORS, `/api/*` routes, pinned to `http://localhost:5062` in dev |
| Auth | `src/Services/Auth/Auth.API` | ASP.NET Core Identity, JWT access tokens, rotating refresh tokens in an HttpOnly cookie |
| Catalog | `src/Services/Catalog/Catalog_API` | Marten-backed products, public reads, admin writes |
| Basket | `src/Basket/Basket.API` | Redis + PostgreSQL, server-side re-pricing, checkout publishing |
| Discount | `src/Services/Discount/Discount.Grpc` | gRPC coupon service |
| Ordering | `src/Services/Ordering/Ordering.API` | SQL Server orders, payment event consumers |
| Payment | `src/Services/Payment/Payment.API` | M-Pesa Daraja STK Push, callback handling, payment events |
| Storefront | `src/Web/projects/storefront` | Angular 21 + SSR-ready shell, customer shopping flow |
| Admin | `src/Web/projects/admin` | Angular 21 SPA for catalog and order management |

Currency is KES. The current launch catalog and seed prices are Kenyan shillings.

## Running the backend

Prerequisites:

- .NET SDK 10+ and the .NET 8 runtime (the original services target `net8.0`)
- Aspire CLI 17+ (`dotnet tool install -g Aspire.Cli`) or `dotnet run`
- Docker or Podman for PostgreSQL, Redis, RabbitMQ and SQL Server
- Node.js 20.19+ and npm for the Angular apps

From the repository root:

```bash
dotnet run --project src/AppHost/AppHost.csproj
```

The AppHost starts Auth, Catalog, Basket, Discount, Ordering, Payment and the gateway together with PostgreSQL, Redis, RabbitMQ and SQL Server. Connection strings, JWT settings and service endpoint URLs are injected automatically.

The gateway is available at `http://localhost:5062`. Auth, Catalog, Basket, Ordering and Payment expose Swagger at `/swagger` on their own Aspire endpoints.

> If you already have an old development database volume, clear the PostgreSQL and SQL Server volumes once. The order/payment schema changed in this iteration.

### Resetting local development data

If Aspire reuses stale containers or the schema changed, stop the AppHost and remove the development volumes, then start it again:

```bash
# Inspect Aspire/Docker containers first
docker ps -a

# Remove the old data volumes (names may differ by Aspire version)
docker volume ls | grep -Ei 'postgres|sqlserver|redis|rabbit'
docker volume rm <postgres-volume> <sqlserver-volume>

dotnet run --project src/AppHost/AppHost.csproj
```

Catalog reseeds when its product store is empty. Auth recreates the admin user from the seed settings on startup.

## Running the Angular apps

```bash
cd src/Web

# Storefront: http://localhost:4200
npm run start:storefront

# Admin: http://localhost:4201
npm run start:admin
```

Both dev servers proxy `/api` to `http://localhost:5062` (see each project's `proxy.conf.json`). If you run the gateway on another host/port, update the proxy target or set `API_BASE_URL` for the SSR server.

Builds:

```bash
npm run build:storefront
npm run build:admin
# or both
npm run build:all
```

### Using the admin app

Open `http://localhost:4201` and sign in with the seeded admin account above (not a customer account). The admin SPA provides:

- **Dashboard** — product/category counts, order counts, paid revenue and recent orders.
- **Products** — create, edit, search and delete catalog products. Prices are entered in KES.
- **Orders** — search and filter by status, update an order's status inline, or open the order detail page for items, delivery address, payment reference and fulfillment updates.

The storefront and admin share the same API client, auth interceptor, guards and models from `src/Web/projects/shared`. Product images are local placeholders in each app's `public/images` directory.

## Authentication

- `POST /api/auth/register` creates a `Customer` and returns a short-lived JWT. A rotating refresh token is set as an HttpOnly cookie.
- `POST /api/auth/login` returns a JWT plus roles.
- `POST /api/auth/refresh` rotates the refresh cookie and returns a new access token.
- `POST /api/auth/logout` revokes the refresh token and clears the cookie.
- `GET /api/auth/me` returns the current identity.

The Angular apps keep the access token in memory only; the refresh token never touches JavaScript.

Development admin account seeded by Auth.API:

- Email: `admin@eshop.local`
- Password: `Admin@12345`

Change these for any non-local environment:

- `AuthSeed__Admin__Email`
- `AuthSeed__Admin__Password`

### Roles and policies

- `Customer`: own basket, own orders, initiate M-Pesa payment.
- `Admin`: catalog CRUD, all orders, order status updates.

JWT configuration is shared by every service:

- `Jwt__Issuer`
- `Jwt__Audience`
- `Jwt__SecretKey` (32+ characters, secret)
- `Jwt__AccessTokenMinutes` (default 15)
- `Jwt__RefreshTokenDays` (default 30)

## Checkout and payment flow

1. The customer adds products to the basket. Basket re-prices every item against Catalog and Discount; client-supplied prices are ignored.
2. `POST /api/basket/checkout` re-prices again, publishes a `BasketCheckoutEvent` containing the real items, and returns an `orderId`.
3. Ordering consumes the event and creates the order with status `AwaitingPayment`.
4. The storefront opens the payment page for that `orderId`.
5. `POST /api/payments/mpesa/stkpush`:
   - validates the order through Ordering using the customer's forwarded JWT,
   - verifies the customer owns the order and that the order is still awaiting payment,
   - normalises the Kenyan phone number,
   - calls Safaricom Daraja STK Push,
   - stores a `PaymentTransaction`.
6. Safaricom calls `POST /api/payments/mpesa/callback`. The service verifies the amount, marks the payment succeeded/failed, and publishes `PaymentSucceededIntegrationEvent` / `PaymentFailedIntegrationEvent`.
7. Ordering consumes the payment event and moves the order to `Paid` or `PaymentFailed`.
8. `GET /api/payments/{id}` and `GET /api/payments/order/{orderId}` return payment state. Pending M-Pesa payments are reconciled with Daraja's status query.

Card data is never sent to or stored by this platform. Card checkout will be added through a hosted provider (Flutterwave or Paystack) once merchant credentials are available. PayPal is deferred until Kenyan business receiving/withdrawal support is confirmed.

## M-Pesa Daraja configuration

Create user secrets for the Payment service (or set the equivalent environment variables):

```bash
dotnet user-secrets --project src/Services/Payment/Payment.API set "Mpesa:Environment" "sandbox"
dotnet user-secrets --project src/Services/Payment/Payment.API set "Mpesa:BaseUrl" "https://sandbox.safaricom.co.ke"
dotnet user-secrets --project src/Services/Payment/Payment.API set "Mpesa:ConsumerKey" "<key>"
dotnet user-secrets --project src/Services/Payment/Payment.API set "Mpesa:ConsumerSecret" "<secret>"
dotnet user-secrets --project src/Services/Payment/Payment.API set "Mpesa:BusinessShortCode" "<shortcode>"
dotnet user-secrets --project src/Services/Payment/Payment.API set "Mpesa:Passkey" "<passkey>"
dotnet user-secrets --project src/Services/Payment/Payment.API set "Mpesa:CallbackUrl" "https://<public-host>/api/payments/mpesa/callback"
dotnet user-secrets --project src/Services/Payment/Payment.API set "Mpesa:CallbackSecret" "<random-string>"
```

If `Mpesa:CallbackSecret` is set, add the same value to the callback URL as `?secret=<value>` or callbacks are rejected. For local testing, expose the gateway with a tunnel, for example `ngrok http 5062`, and use the tunnel URL in `Mpesa:CallbackUrl`.

`Mpesa:IsConfigured` must be true (credentials, shortcode, passkey and callback URL present) before STK Push will be accepted.

## Gateway routes

| Public route | Service |
| --- | --- |
| `/api/auth/*` | Auth.API `/auth/*` |
| `/api/catalog/*` | Catalog.API `/*` |
| `/api/basket/*` | Basket.API `/basket/*` |
| `/api/orders/*` | Ordering.API `/orders/*` |
| `/api/payments/*` | Payment.API `/payments/*` |

Allowed frontend origins are configured under `Cors:AllowedOrigins` in the gateway (`http://localhost:4200` and `http://localhost:4201` by default).

## Main API endpoints

Auth:

- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `POST /api/auth/logout`
- `GET /api/auth/me`

Catalog:

- `GET /api/catalog/products?pageNumber=1&pageSize=100` - public
- `GET /api/catalog/products/{id}` - public
- `GET /api/catalog/products/category/{category}` - public
- `POST/PUT/DELETE /api/catalog/products*` - Admin

Basket (identity comes from the JWT):

- `GET /api/basket`
- `POST /api/basket`
- `DELETE /api/basket`
- `POST /api/basket/checkout`

Ordering:

- `GET /api/orders` - Admin, paginated
- `GET /api/orders/id/{id}` - owner or Admin
- `GET /api/orders/customer/me` - Customer
- `GET /api/orders/{orderName}` - Admin
- `POST/PUT /api/orders`, `DELETE /api/orders/{id}` - Admin

Payments:

- `POST /api/payments/mpesa/stkpush` - Customer
- `POST /api/payments/mpesa/callback` - anonymous, Safaricom
- `GET /api/payments/{id}` - owner or Admin
- `GET /api/payments/order/{orderId}` - owner or Admin

## Known limitations

- The original services target .NET 8, which is out of support; upgrading them to .NET 10 is still pending.
- Marten 6.x/7.x currently reports NuGet security warnings; plan an upgrade.
- Card and PayPal checkout are UI placeholders until provider merchant accounts are available.
- Product images are local placeholders in both Angular apps; a media storage service is not implemented yet.
- Payment events are published after the local DB write without an outbox. For production, add a transactional outbox.
