using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.ValidateMigration;

namespace LivreWatt.Onboarding.Api.Features.ValidateMigration;

public static class ValidateMigrationEndpoint
{
    // A distribuidora validou o pedido. Sucesso responde 204 (sem corpo). Pedido inexistente: 404.
    // Transição que o estado atual não permite: 400. Conflito de concorrência: 409.
    public static IEndpointRouteBuilder MapValidateMigration(this IEndpointRouteBuilder app)
    {
        app.MapPost("/migrations/{id:guid}/validate", async (
            Guid id,
            ICommandHandler<ValidateMigrationCommand> handler,
            CancellationToken ct) =>
        {
            await handler.Handle(new ValidateMigrationCommand(id), ct);

            return Results.NoContent();
        })
            .RequireAuthorization(LivreWattPolicies.CanOperate);

        return app;
    }
}
