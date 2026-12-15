using LivreWatt.Onboarding.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace LivreWatt.Onboarding.Api;

// Transforma a violação de uma regra de negócio em resposta 400, em um só lugar,
// para todos os endpoints. Outras exceções seguem como erro 500.
public sealed class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
            return false;

        await Results.Problem(
                title: "Regra de negócio violada",
                detail: domainException.Message,
                statusCode: StatusCodes.Status400BadRequest)
            .ExecuteAsync(httpContext);

        return true;
    }
}
