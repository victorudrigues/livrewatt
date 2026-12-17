using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.GetMigrationRequest;

namespace LivreWatt.Onboarding.Api.Features.GetMigrationRequest;

public static class GetMigrationRequestEndpoint
{
    // Devolve o pedido com o estado atual e o histórico. Pedido inexistente: 404.
    public static IEndpointRouteBuilder MapGetMigrationRequest(this IEndpointRouteBuilder app)
    {
        app.MapGet("/migrations/{id:guid}", async (
            Guid id,
            IQueryHandler<GetMigrationRequestQuery, MigrationRequestDetails> handler,
            CancellationToken ct) =>
            Results.Ok(await handler.Handle(new GetMigrationRequestQuery(id), ct)))
            .RequireAuthorization(LivreWattPolicies.CanRead);

        return app;
    }
}
