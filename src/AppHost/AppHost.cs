var builder = DistributedApplication.CreateBuilder(args);

// Shared infrastructure.
var postgres = builder.AddPostgres("postgres").WithDataVolume();
var catalogDb = postgres.AddDatabase("catalogdb");
var basketDb = postgres.AddDatabase("basketdb");
var authDb = postgres.AddDatabase("authdb");
var paymentDb = postgres.AddDatabase("paymentdb");

const string jwtIssuer = "eshop-api";
const string jwtAudience = "eshop-client";
const string adminEmail = "admin@eshop.local";
const string adminPassword = "Admin@12345";

// Generated once and persisted so every service signs/validates tokens with the same strong key.
var jwtSecret = builder.AddParameter(
    "jwt-secret",
    new GenerateParameterDefault { MinLength = 64 },
    secret: true,
    persist: true);

const string accessTokenMinutes = "15";
const string refreshTokenDays = "30";

var redis = builder.AddRedis("redis").WithDataVolume();
var rabbitmq = builder.AddRabbitMQ("rabbitmq").WithDataVolume();

var sqlServer = builder.AddSqlServer("sqlserver").WithDataVolume();
var orderingDb = sqlServer.AddDatabase("orderingdb");

var auth = builder.AddDotnetProject("auth", "../Services/Auth/Auth.API/Auth.API.csproj")
       .WithReference(authDb, connectionName: "Database")
       .WithEnvironment("Jwt__Issuer", jwtIssuer)
       .WithEnvironment("Jwt__Audience", jwtAudience)
       .WithEnvironment("Jwt__SecretKey", jwtSecret)
       .WithEnvironment("Jwt__AccessTokenMinutes", accessTokenMinutes)
       .WithEnvironment("Jwt__RefreshTokenDays", refreshTokenDays)
       .WithEnvironment("AuthSeed__Admin__Email", adminEmail)
       .WithEnvironment("AuthSeed__Admin__Password", adminPassword)
       .WithHttpHealthCheck("/health")
       .WaitFor(authDb);

var discount = builder.AddDotnetProject("discount", "../Services/Discount/Discount.Grpc/Discount.Grpc.csproj");

var catalog = builder.AddDotnetProject("catalog", "../Services/Catalog/Catalog_API/Catalog.API.csproj")
       .WithReference(catalogDb, connectionName: "Database")
       .WithEnvironment("Jwt__Issuer", jwtIssuer)
       .WithEnvironment("Jwt__Audience", jwtAudience)
       .WithEnvironment("Jwt__SecretKey", jwtSecret)
       .WithHttpHealthCheck("/health")
       .WaitFor(catalogDb)
       .WaitFor(auth);

var basket = builder.AddDotnetProject("basket", "../Basket/Basket.API/Basket.API.csproj")
       .WithReference(basketDb, connectionName: "Database")
       .WithReference(redis, connectionName: "Redis")
       .WithReference(rabbitmq, connectionName: "MessageBroker")
       .WithEnvironment("GrpcSettings__DiscountUrl", discount.GetEndpoint("https"))
       .WithEnvironment("Catalog__BaseUrl", catalog.GetEndpoint("http"))
       .WithEnvironment("Jwt__Issuer", jwtIssuer)
       .WithEnvironment("Jwt__Audience", jwtAudience)
       .WithEnvironment("Jwt__SecretKey", jwtSecret)
       .WithHttpHealthCheck("/health")
       .WaitFor(basketDb)
       .WaitFor(redis)
       .WaitFor(rabbitmq)
       .WaitFor(discount)
       .WaitFor(auth);

var ordering = builder.AddDotnetProject("ordering", "../Services/Ordering/Ordering.API/Ordering.API.csproj")
       .WithReference(orderingDb, connectionName: "Database")
       .WithReference(rabbitmq, connectionName: "MessageBroker")
       .WithEnvironment("Jwt__Issuer", jwtIssuer)
       .WithEnvironment("Jwt__Audience", jwtAudience)
       .WithEnvironment("Jwt__SecretKey", jwtSecret)
       .WithHttpHealthCheck("/health")
       .WaitFor(orderingDb)
       .WaitFor(rabbitmq)
       .WaitFor(auth);

var payment = builder.AddDotnetProject("payment", "../Services/Payment/Payment.API/Payment.API.csproj")
       .WithReference(paymentDb, connectionName: "Database")
       .WithReference(rabbitmq, connectionName: "MessageBroker")
       .WithEnvironment("Ordering__BaseUrl", ordering.GetEndpoint("http"))
       .WithEnvironment("Jwt__Issuer", jwtIssuer)
       .WithEnvironment("Jwt__Audience", jwtAudience)
       .WithEnvironment("Jwt__SecretKey", jwtSecret)
       .WithHttpHealthCheck("/health")
       .WaitFor(paymentDb)
       .WaitFor(rabbitmq)
       .WaitFor(ordering)
       .WaitFor(auth);

builder.AddDotnetProject("gateway", "../Gateway/Gateway.csproj")
       // Pin the dev gateway port so the Angular dev-server proxy is predictable.
       .WithHttpEndpoint(port: 5062, name: "http")
       .WithEnvironment("ReverseProxy__Clusters__auth__Destinations__destination1__Address", auth.GetEndpoint("http"))
       .WithEnvironment("ReverseProxy__Clusters__catalog__Destinations__destination1__Address", catalog.GetEndpoint("http"))
       .WithEnvironment("ReverseProxy__Clusters__basket__Destinations__destination1__Address", basket.GetEndpoint("http"))
       .WithEnvironment("ReverseProxy__Clusters__ordering__Destinations__destination1__Address", ordering.GetEndpoint("http"))
       .WithEnvironment("ReverseProxy__Clusters__payment__Destinations__destination1__Address", payment.GetEndpoint("http"))
       .WithHttpHealthCheck("/health")
       .WaitFor(auth)
       .WaitFor(catalog)
       .WaitFor(basket)
       .WaitFor(ordering)
       .WaitFor(payment);

builder.Build().Run();
