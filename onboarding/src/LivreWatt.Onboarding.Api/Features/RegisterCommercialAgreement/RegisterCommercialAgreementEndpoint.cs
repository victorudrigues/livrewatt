using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.RegisterCommercialAgreement;

namespace LivreWatt.Onboarding.Api.Features.RegisterCommercialAgreement;

public sealed record RegisterCommercialAgreementBody(
    string ConsumerUnitCode,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal ContractedAverageMw,
    decimal PricePerMwh);

public static class RegisterCommercialAgreementEndpoint
{
    public static IEndpointRouteBuilder MapRegisterCommercialAgreement(this IEndpointRouteBuilder app)
    {
        app.MapPost("/commercial-agreements", async (
            RegisterCommercialAgreementBody body,
            ICommandHandler<RegisterCommercialAgreementCommand, Guid> handler,
            CancellationToken ct) =>
        {
            var id = await handler.Handle(
                new RegisterCommercialAgreementCommand(
                    body.ConsumerUnitCode,
                    body.StartDate,
                    body.EndDate,
                    body.ContractedAverageMw,
                    body.PricePerMwh),
                ct);

            return Results.Json(new { id }, statusCode: StatusCodes.Status201Created);
        })
            .RequireAuthorization(LivreWattPolicies.CanOperate);

        return app;
    }
}
