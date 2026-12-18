namespace LivreWatt.ApiGateway.Bff;

// Defesa contra CSRF para as chamadas autenticadas por cookie: exige um cabeçalho que um
// formulário de outro site não consegue enviar. Um fetch de outra origem que tente enviá-lo
// dispara o preflight de CORS, que o gateway não libera.
internal sealed class AntiforgeryHeaderMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-CSRF";

    public async Task InvokeAsync(HttpContext context)
    {
        if (BffPaths.IsAjax(context.Request.Path) && context.Request.Headers[HeaderName] != "1")
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Requisição recusada",
                detail = $"Cabeçalho {HeaderName} ausente."
            }, context.RequestAborted);
            return;
        }

        await next(context);
    }
}
