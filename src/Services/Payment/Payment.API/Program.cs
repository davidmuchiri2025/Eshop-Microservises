using Payment.API;
using Payment.API.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPaymentServices(builder.Configuration);

var app = builder.Build();

app.UsePaymentServices();

await app.InitialiseDatabaseAsync();

app.Run();
