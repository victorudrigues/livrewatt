using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.RequestMigration;

namespace LivreWatt.Onboarding.Api.Features.RequestMigration;

public sealed record RequestMigrationBody(string ConsumerUnitCode, DateOnly MigrationDate);

public static class RequestMigrationEndpoint
{
    public static IEndpointRouteBuilder MapRequestMigration(this IEndpointRouteBuilder app)
    {
        app.MapPost("/migrations", async (
            RequestMigrationBody body,
            ICommandHandler<RequestMigrationCommand, Guid> handler,
            CancellationToken ct) =>
        {
            var id = await handler.Handle(
                new RequestMigrationCommand(body.ConsumerUnitCode, body.MigrationDate), ct);

            return Results.Json(new { id }, statusCode: StatusCodes.Status201Created);
        })
            .RequireAuthorization(LivreWattPolicies.CanOperate);

        return app;
    }
}
