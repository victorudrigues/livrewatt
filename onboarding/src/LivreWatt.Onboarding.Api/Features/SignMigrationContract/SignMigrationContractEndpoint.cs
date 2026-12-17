using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.SignMigrationContract;

namespace LivreWatt.Onboarding.Api.Features.SignMigrationContract;

public static class SignMigrationContractEndpoint
{
    // O contrato de compra (CCV) foi assinado. Sucesso responde 204 (sem corpo). Pedido inexistente: 404.
    // Transição que o estado atual não permite: 400. Conflito de concorrência: 409.
    public static IEndpointRouteBuilder MapSignMigrationContract(this IEndpointRouteBuilder app)
    {
        app.MapPost("/migrations/{id:guid}/sign-contract", async (
            Guid id,
            ICommandHandler<SignMigrationContractCommand> handler,
            CancellationToken ct) =>
        {
            await handler.Handle(new SignMigrationContractCommand(id), ct);

            return Results.NoContent();
        })
            .RequireAuthorization(LivreWattPolicies.CanOperate);

        return app;
    }
}
