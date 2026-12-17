using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.RejectMigration;

namespace LivreWatt.Onboarding.Api.Features.RejectMigration;

public sealed record RejectMigrationBody(string Reason);

public static class RejectMigrationEndpoint
{
    // Recusa o pedido. O motivo é obrigatório. Sucesso responde 204 (sem corpo). Pedido inexistente: 404.
    // Transição que o estado atual não permite: 400. Conflito de concorrência: 409.
    public static IEndpointRouteBuilder MapRejectMigration(this IEndpointRouteBuilder app)
    {
        app.MapPost("/migrations/{id:guid}/reject", async (
            Guid id,
            RejectMigrationBody body,
            ICommandHandler<RejectMigrationCommand> handler,
            CancellationToken ct) =>
        {
            await handler.Handle(new RejectMigrationCommand(id, body.Reason), ct);

            return Results.NoContent();
        })
            .RequireAuthorization(LivreWattPolicies.CanManage);

        return app;
    }
}
