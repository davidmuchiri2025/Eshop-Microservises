using BuildingBlocks.Authentication;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Messaging.MassTransit;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Payment.API.Data;
using Payment.API.Options;
using Payment.API.Services;

namespace Payment.API;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("The Payment database connection string is not configured.");

        services.AddDbContext<PaymentDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.Configure<MpesaOptions>(configuration.GetSection(MpesaOptions.SectionName));

        services.AddHttpClient<IDarajaClient, DarajaClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient<IOrderingClient, OrderingClient>(client =>
        {
            var orderingUrl = configuration["Ordering:BaseUrl"]
                ?? throw new InvalidOperationException("Ordering:BaseUrl is not configured.");

            client.BaseAddress = new Uri(orderingUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddScoped<IPaymentCompletionService, PaymentCompletionService>();

        services.AddMessageBroker(configuration);

        services.AddCarter();
        services.AddEndpointsApiExplorer();
        services.AddJwtSwagger();
        services.AddJwtAuthentication(configuration);
        services.AddExceptionHandler<CustomExceptionHandler>();

        services.AddHealthChecks()
            .AddNpgSql(connectionString);

        return services;
    }

    public static WebApplication UsePaymentServices(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        app.UseExceptionHandler(options => { });
        app.UseJwtAuthentication();

        app.UseHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
        });

        app.MapCarter();

        return app;
    }
}
