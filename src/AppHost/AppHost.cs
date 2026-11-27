var builder = DistributedApplication.CreateBuilder(args);

// Shared infrastructure.
var postgres = builder.AddPostgres("postgres").WithDataVolume();
var catalogDb = postgres.AddDatabase("catalogdb");
var basketDb = postgres.AddDatabase("basketdb");

var redis = builder.AddRedis("redis").WithDataVolume();
var rabbitmq = builder.AddRabbitMQ("rabbitmq").WithDataVolume();

var sqlServer = builder.AddSqlServer("sqlserver").WithDataVolume();
var orderingDb = sqlServer.AddDatabase("orderingdb");

var discount = builder.AddDotnetProject("discount", "../Services/Discount/Discount.Grpc/Discount.Grpc.csproj");

builder.AddDotnetProject("catalog", "../Services/Catalog/Catalog_API/Catalog.API.csproj")
       .WithReference(catalogDb, connectionName: "Database")
       .WithHttpHealthCheck("/health")
       .WaitFor(catalogDb);

builder.AddDotnetProject("basket", "../Basket/Basket.API/Basket.API.csproj")
       .WithReference(basketDb, connectionName: "Database")
       .WithReference(redis, connectionName: "Redis")
       .WithReference(rabbitmq, connectionName: "MessageBroker")
       .WithEnvironment("GrpcSettings__DiscountUrl", discount.GetEndpoint("https"))
       .WithHttpHealthCheck("/health")
       .WaitFor(basketDb)
       .WaitFor(redis)
       .WaitFor(rabbitmq)
       .WaitFor(discount);

builder.AddDotnetProject("ordering", "../Services/Ordering/Ordering.API/Ordering.API.csproj")
       .WithReference(orderingDb, connectionName: "Database")
       .WithReference(rabbitmq, connectionName: "MessageBroker")
       .WithHttpHealthCheck("/health")
       .WaitFor(orderingDb)
       .WaitFor(rabbitmq);

builder.Build().Run();
