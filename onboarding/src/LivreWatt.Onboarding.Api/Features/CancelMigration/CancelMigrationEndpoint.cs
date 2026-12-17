using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.CancelMigration;

namespace LivreWatt.Onboarding.Api.Features.CancelMigration;

public sealed record CancelMigrationBody(string Reason);

public static class CancelMigrationEndpoint
{
    // Cancela o pedido. O motivo é obrigatório. Sucesso responde 204 (sem corpo). Pedido inexistente: 404.
    // Transição que o estado atual não permite: 400. Conflito de concorrência: 409.
    public static IEndpointRouteBuilder MapCancelMigration(this IEndpointRouteBuilder app)
    {
        app.MapPost("/migrations/{id:guid}/cancel", async (
            Guid id,
            CancelMigrationBody body,
            ICommandHandler<CancelMigrationCommand> handler,
            CancellationToken ct) =>
        {
            await handler.Handle(new CancelMigrationCommand(id, body.Reason), ct);

            return Results.NoContent();
        })
            .RequireAuthorization(LivreWattPolicies.CanManage);

        return app;
    }
}
