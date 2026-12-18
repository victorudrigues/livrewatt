using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LivreWatt.ApiGateway.Tests;

// Monta o cookie de sessão com o mesmo formato e as mesmas chaves do gateway, sem passar pelo
// Keycloak: o login de verdade é coberto pelo teste de ponta a ponta.
internal static class TestSession
{
    public static string Cookie<TEntry>(WebApplicationFactory<TEntry> factory, string sub, string sid, DateTimeOffset? issuedUtc = null)
        where TEntry : class
    {
        var options = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);

        var identity = new ClaimsIdentity(
            [new Claim("sub", sub), new Claim("sid", sid), new Claim("preferred_username", "operador")],
            authenticationType: "teste", nameType: "preferred_username", roleType: "role");

        var properties = new AuthenticationProperties { IssuedUtc = issuedUtc ?? DateTimeOffset.UtcNow };
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), properties, CookieAuthenticationDefaults.AuthenticationScheme);

        return $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";
    }
}
