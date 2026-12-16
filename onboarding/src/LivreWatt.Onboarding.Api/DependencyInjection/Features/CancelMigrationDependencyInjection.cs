using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.CancelMigration;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class CancelMigrationDependencyInjection
{
    public static IServiceCollection AddCancelMigration(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CancelMigrationCommand>, CancelMigrationHandler>();

        return services;
    }
}
