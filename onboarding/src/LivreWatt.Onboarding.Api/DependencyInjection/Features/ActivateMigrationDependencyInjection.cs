using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.ActivateMigration;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class ActivateMigrationDependencyInjection
{
    public static IServiceCollection AddActivateMigration(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<ActivateMigrationCommand>, ActivateMigrationHandler>();

        return services;
    }
}
