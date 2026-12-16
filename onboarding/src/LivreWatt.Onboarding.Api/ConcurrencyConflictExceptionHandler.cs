using LivreWatt.Onboarding.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace LivreWatt.Onboarding.Api;

// Duas operações mudaram o mesmo registro ao mesmo tempo: a que perdeu recebe 409 (conflito).
// O cliente deve consultar o estado atual e decidir se tenta de novo.
public sealed class ConcurrencyConflictExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ConcurrencyConflictException conflict)
            return false;

        await Results.Problem(
                title: "Conflito de concorrência",
                detail: conflict.Message,
                statusCode: StatusCodes.Status409Conflict)
            .ExecuteAsync(httpContext);

        return true;
    }
}
