using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.ValidateMigration;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class ValidateMigrationDependencyInjection
{
    public static IServiceCollection AddValidateMigration(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<ValidateMigrationCommand>, ValidateMigrationHandler>();

        return services;
    }
}
