using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.ActivateMigration;

namespace LivreWatt.Onboarding.Api.Features.ActivateMigration;

public static class ActivateMigrationEndpoint
{
    // A migração entrou em vigor. Sucesso responde 204 (sem corpo). Pedido inexistente: 404.
    // Transição que o estado atual não permite: 400. Conflito de concorrência: 409.
    public static IEndpointRouteBuilder MapActivateMigration(this IEndpointRouteBuilder app)
    {
        app.MapPost("/migrations/{id:guid}/activate", async (
            Guid id,
            ICommandHandler<ActivateMigrationCommand> handler,
            CancellationToken ct) =>
        {
            await handler.Handle(new ActivateMigrationCommand(id), ct);

            return Results.NoContent();
        })
            .RequireAuthorization(LivreWattPolicies.CanOperate);

        return app;
    }
}
