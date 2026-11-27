using BuildingBlocks.Messaging.MassTransit;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace BuildingBlocks.Messaging.MassTransit;
public static class Extentions
{
    public static IServiceCollection AddMessageBroker
        (this IServiceCollection services, IConfiguration configuration, Assembly? assembly = null)
    {
        services.AddMassTransit(config =>
        {
            config.SetKebabCaseEndpointNameFormatter();

            if (assembly != null)
                config.AddConsumers(assembly);

            config.UsingRabbitMq((context, configurator) =>
            {
                // Aspire injects a complete connection string (including credentials);
                // fall back to the explicit host/user/password settings for local runs.
                var connectionString = configuration.GetConnectionString("MessageBroker");

                if (connectionString is not null)
                {
                    configurator.Host(new Uri(connectionString));
                }
                else
                {
                    configurator.Host(new Uri(configuration["MessageBroker:Host"]!), host =>
                    {
                        host.Username(configuration["MessageBroker:UserName"]!);
                        host.Password(configuration["MessageBroker:Password"]!);
                    });
                }

                configurator.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
