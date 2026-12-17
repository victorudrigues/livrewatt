using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.ListMigrationRequests;

namespace LivreWatt.Onboarding.Api.Features.ListMigrationRequests;

public static class ListMigrationRequestsEndpoint
{
    // Lista os pedidos; ?status=2 filtra por estado. Estado que não existe: 400.
    public static IEndpointRouteBuilder MapListMigrationRequests(this IEndpointRouteBuilder app)
    {
        app.MapGet("/migrations", async (
            int? status,
            IQueryHandler<ListMigrationRequestsQuery, IReadOnlyList<MigrationRequestSummary>> handler,
            CancellationToken ct) =>
            Results.Ok(await handler.Handle(new ListMigrationRequestsQuery(status), ct)))
            .RequireAuthorization(LivreWattPolicies.CanRead);

        return app;
    }
}
