using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rebus.Bus;
using Rebus.Config;
using Rebus.Config.Outbox;
using Rebus.Retry.Simple;

namespace LivreWatt.BuildingBlocks.Messaging;

public static class MessagingExtensions
{
    public static IServiceCollection AddMessaging(
        this IServiceCollection services,
        IConfiguration configuration,
        Func<IBus, Task>? subscribe = null)
    {
        var connection = configuration["RabbitMq:ConnectionString"]
            ?? throw new InvalidOperationException("RabbitMq:ConnectionString não configurado.");
        var queue = configuration["RabbitMq:QueueName"]
            ?? throw new InvalidOperationException("RabbitMq:QueueName não configurado.");

        // Serviços sem SQL Server (Relatórios) ficam sem Outbox.
        var sql = configuration.GetConnectionString("Sql");

        services.AddRebus(
            rebus =>
            {
                rebus
                    .Transport(t => t.UseRabbitMq(connection, queue))
                    .Options(o => o.RetryStrategy(
                        errorQueueName: $"{queue}.error",
                        maxDeliveryAttempts: 5));

                if (sql is not null)
                    rebus.Outbox(o => o.StoreInSqlServer(sql, "RebusOutbox"));

                return rebus;
            },
            onCreated: async bus =>
            {
                if (subscribe is not null) await subscribe(bus);
            });

        return services;
    }
}
