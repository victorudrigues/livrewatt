using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.RejectMigration;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class RejectMigrationDependencyInjection
{
    public static IServiceCollection AddRejectMigration(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<RejectMigrationCommand>, RejectMigrationHandler>();

        return services;
    }
}
