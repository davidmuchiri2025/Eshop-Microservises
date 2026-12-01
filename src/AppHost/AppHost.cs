var builder = DistributedApplication.CreateBuilder(args);

// Shared infrastructure.
var postgres = builder.AddPostgres("postgres").WithDataVolume();
var catalogDb = postgres.AddDatabase("catalogdb");
var basketDb = postgres.AddDatabase("basketdb");
var authDb = postgres.AddDatabase("authdb");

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

var redis = builder.AddRedis("redis").WithDataVolume();
var rabbitmq = builder.AddRabbitMQ("rabbitmq").WithDataVolume();

var sqlServer = builder.AddSqlServer("sqlserver").WithDataVolume();
var orderingDb = sqlServer.AddDatabase("orderingdb");

var auth = builder.AddDotnetProject("auth", "../Services/Auth/Auth.API/Auth.API.csproj")
       .WithReference(authDb, connectionName: "Database")
       .WithEnvironment("Jwt__Issuer", jwtIssuer)
       .WithEnvironment("Jwt__Audience", jwtAudience)
       .WithEnvironment("Jwt__SecretKey", jwtSecret)
       .WithEnvironment("AuthSeed__Admin__Email", adminEmail)
       .WithEnvironment("AuthSeed__Admin__Password", adminPassword)
       .WithHttpHealthCheck("/health")
       .WaitFor(authDb);

var discount = builder.AddDotnetProject("discount", "../Services/Discount/Discount.Grpc/Discount.Grpc.csproj");

builder.AddDotnetProject("catalog", "../Services/Catalog/Catalog_API/Catalog.API.csproj")
       .WithReference(catalogDb, connectionName: "Database")
       .WithEnvironment("Jwt__Issuer", jwtIssuer)
       .WithEnvironment("Jwt__Audience", jwtAudience)
       .WithEnvironment("Jwt__SecretKey", jwtSecret)
       .WithHttpHealthCheck("/health")
       .WaitFor(catalogDb)
       .WaitFor(auth);

builder.AddDotnetProject("basket", "../Basket/Basket.API/Basket.API.csproj")
       .WithReference(basketDb, connectionName: "Database")
       .WithReference(redis, connectionName: "Redis")
       .WithReference(rabbitmq, connectionName: "MessageBroker")
       .WithEnvironment("GrpcSettings__DiscountUrl", discount.GetEndpoint("https"))
       .WithEnvironment("Jwt__Issuer", jwtIssuer)
       .WithEnvironment("Jwt__Audience", jwtAudience)
       .WithEnvironment("Jwt__SecretKey", jwtSecret)
       .WithHttpHealthCheck("/health")
       .WaitFor(basketDb)
       .WaitFor(redis)
       .WaitFor(rabbitmq)
       .WaitFor(discount)
       .WaitFor(auth);

builder.AddDotnetProject("ordering", "../Services/Ordering/Ordering.API/Ordering.API.csproj")
       .WithReference(orderingDb, connectionName: "Database")
       .WithReference(rabbitmq, connectionName: "MessageBroker")
       .WithEnvironment("Jwt__Issuer", jwtIssuer)
       .WithEnvironment("Jwt__Audience", jwtAudience)
       .WithEnvironment("Jwt__SecretKey", jwtSecret)
       .WithHttpHealthCheck("/health")
       .WaitFor(orderingDb)
       .WaitFor(rabbitmq)
       .WaitFor(auth);

builder.Build().Run();
