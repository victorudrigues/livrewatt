using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.RegisterContract;

namespace LivreWatt.Onboarding.Api.Features.RegisterContract;

public sealed record RegisterContractBody(
    string ConsumerUnitCode,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal ContractedAverageMw,
    decimal PricePerMwh);

public static class RegisterContractEndpoint
{
    public static IEndpointRouteBuilder MapRegisterContract(this IEndpointRouteBuilder app)
    {
        app.MapPost("/contracts", async (
            RegisterContractBody body,
            ICommandHandler<RegisterContractCommand, Guid> handler,
            CancellationToken ct) =>
        {
            var id = await handler.Handle(
                new RegisterContractCommand(
                    body.ConsumerUnitCode,
                    body.StartDate,
                    body.EndDate,
                    body.ContractedAverageMw,
                    body.PricePerMwh),
                ct);

            return Results.Json(new { id }, statusCode: StatusCodes.Status201Created);
        });

        return app;
    }
}
