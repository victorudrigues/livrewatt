using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.GetMigrationRequest;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class GetMigrationRequestDependencyInjection
{
    public static IServiceCollection AddGetMigrationRequest(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetMigrationRequestQuery, MigrationRequestDetails>, GetMigrationRequestHandler>();

        return services;
    }
}
