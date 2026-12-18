using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.BuildingBlocks.Messaging;
using LivreWatt.Onboarding.Infra.Data.Context;
using LivreWatt.Onboarding.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Rebus.Config;

namespace LivreWatt.Onboarding.Api.Extensions;

// Configuração de infraestrutura: tudo que depende de appsettings, user-secrets
// ou variáveis de ambiente (banco de dados, relógio e broker de mensagens).
public static class BuilderExtensions
{
    public static IServiceCollection AddDatabase(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Sql")
            ?? throw new InvalidOperationException("ConnectionStrings:Sql não configurado.");

        services.AddDbContext<OnboardingDbContext>(o => o.UseSqlServer(connectionString));

        return services;
    }

    public static IServiceCollection AddProviders(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        return services;
    }

    // Liga o Rebus/RabbitMQ e declara quais eventos este serviço assina.
    public static IServiceCollection AddMessagingBus(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMessaging(
            configuration,
            subscribe: bus => bus.Subscribe<MigrationRequested>());

        return services;
    }
}
