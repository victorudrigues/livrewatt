using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.RequestMigration;
using Rebus.Config;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class RequestMigrationDependencyInjection
{
    public static IServiceCollection AddRequestMigration(this IServiceCollection services)
    {
        // Quem recebe o pedido (POST /migrations).
        services.AddScoped<ICommandHandler<RequestMigrationCommand, Guid>, RequestMigrationHandler>();

        // Quem consome o evento MigrationRequested (handlers do Rebus desta feature).
        services.AutoRegisterHandlersFromAssemblyOf<MigrationRequestedHandler>();

        return services;
    }
}
