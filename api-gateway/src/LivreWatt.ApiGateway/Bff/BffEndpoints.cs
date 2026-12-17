using System.Security.Claims;
using LivreWatt.BuildingBlocks.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace LivreWatt.ApiGateway.Bff;

public static class BffEndpoints
{
    public static IEndpointRouteBuilder MapBffEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(BffPaths.Login, (string? returnUrl) =>
                Results.Challenge(
                    new AuthenticationProperties { RedirectUri = LocalReturnUrl.Sanitize(returnUrl) },
                    [OpenIdConnectDefaults.AuthenticationScheme]))
            .AllowAnonymous();

        // O front pergunta quem está logado. Os perfis servem só para mostrar ou esconder
        // botões: quem autoriza de fato é cada serviço, pelo token.
        app.MapGet(BffPaths.User, (ClaimsPrincipal user) =>
            {
                if (user.Identity?.IsAuthenticated != true)
                    return Results.Unauthorized();

                var sid = user.FindFirstValue("sid") ?? string.Empty;

                return Results.Ok(new
                {
                    name = user.FindFirstValue("name") ?? user.Identity.Name,
                    username = user.Identity.Name,
                    roles = user.FindAll(SecurityExtensions.RoleClaimType).Select(c => c.Value).Distinct().ToArray(),
                    logoutUrl = $"{BffPaths.Logout}?sid={Uri.EscapeDataString(sid)}"
                });
            })
            .AllowAnonymous();

        // Logout por navegação (GET). O sid da sessão é a proteção contra CSRF: outro site não o
        // conhece, então não consegue derrubar a sessão de ninguém com um link.
        app.MapGet(BffPaths.Logout, (string? sid, ClaimsPrincipal user) =>
            {
                if (user.Identity?.IsAuthenticated != true)
                    return Results.Redirect("/");

                var expected = user.FindFirstValue("sid");
                if (string.IsNullOrEmpty(expected) || !string.Equals(sid, expected, StringComparison.Ordinal))
                    return Results.BadRequest();

                return Results.SignOut(
                    new AuthenticationProperties { RedirectUri = "/" },
                    [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]);
            })
            .AllowAnonymous();

        return app;
    }
}
