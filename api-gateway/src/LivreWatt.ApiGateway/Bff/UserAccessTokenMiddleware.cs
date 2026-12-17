using Duende.AccessTokenManagement.OpenIdConnect;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace LivreWatt.ApiGateway.Bff;

// Antes de encaminhar para a API, obtém o access token do usuário guardado na sessão,
// renovando-o com o refresh token se estiver vencido. Se a renovação falhar (sessão encerrada
// no Keycloak), encerra a sessão local e responde 401, para o front mandar ao login.
internal sealed class UserAccessTokenMiddleware(RequestDelegate next)
{
    public const string ItemKey = "livrewatt.user-access-token";

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments(BffPaths.Api) || context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var result = await context.GetUserAccessTokenAsync(ct: context.RequestAborted);

        if (!result.Succeeded)
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        context.Items[ItemKey] = result.Token.AccessToken.ToString();
        await next(context);
    }
}
