using System.Security.Claims;
using LivreWatt.ApiGateway.Bff;

namespace LivreWatt.ApiGateway.Hardening;

// Toda recusa de acesso vira um evento de log com o mesmo formato, para um coletor contar e
// alertar (rajada de 401 de um IP, 403 repetido de um usuário, 429). O caminho vai sem a query
// string, que pode carregar o sid da sessão.
internal sealed class SecurityEventLoggingMiddleware(RequestDelegate next, ILogger<SecurityEventLoggingMiddleware> logger)
{
    public static readonly EventId AccessDenied = new(4001, "AcessoRecusado");

    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        var status = context.Response.StatusCode;

        // O front pergunta "quem está logado?" a cada carga da página; o 401 de quem ainda não
        // entrou é resposta normal, e contá-lo afogaria os eventos que interessam.
        if (status == StatusCodes.Status401Unauthorized && context.Request.Path.Equals(BffPaths.User))
            return;

        if (status is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden or StatusCodes.Status429TooManyRequests)
        {
            logger.LogWarning(
                AccessDenied,
                "Acesso recusado: {StatusCode} {Method} {Path} usuário {UserId} IP {RemoteIp}",
                status,
                context.Request.Method,
                context.Request.Path.Value,
                context.User.FindFirstValue("sub") ?? "anônimo",
                context.Connection.RemoteIpAddress?.ToString());
        }
    }
}
