using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.ListMigrationRequests;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class ListMigrationRequestsDependencyInjection
{
    public static IServiceCollection AddListMigrationRequests(this IServiceCollection services)
    {
        services.AddScoped<
            IQueryHandler<ListMigrationRequestsQuery, IReadOnlyList<MigrationRequestSummary>>,
            ListMigrationRequestsHandler>();

        return services;
    }
}
