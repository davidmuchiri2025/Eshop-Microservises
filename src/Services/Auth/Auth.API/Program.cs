using Auth.API;
using Auth.API.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthServices(builder.Configuration);

var app = builder.Build();

app.UseAuthServices();

await app.InitialiseDatabaseAsync();

app.Run();
