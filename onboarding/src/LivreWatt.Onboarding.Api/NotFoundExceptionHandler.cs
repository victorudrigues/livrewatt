using LivreWatt.Onboarding.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace LivreWatt.Onboarding.Api;

// Registro que não existe vira resposta 404, em um só lugar, para todos os endpoints.
public sealed class NotFoundExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not NotFoundException notFound)
            return false;

        await Results.Problem(
                title: "Não encontrado",
                detail: notFound.Message,
                statusCode: StatusCodes.Status404NotFound)
            .ExecuteAsync(httpContext);

        return true;
    }
}
