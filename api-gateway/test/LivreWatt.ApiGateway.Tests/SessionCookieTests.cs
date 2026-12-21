using LivreWatt.ApiGateway.Bff;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LivreWatt.ApiGateway.Tests;

public sealed class SessionCookieTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    // O navegador só aceita um cookie __Host-Http- que cumpra todas estas regras; se alguma
    // mudar, ele descarta o cookie em silêncio e o login para de funcionar.
    [Fact]
    public void Cookie_de_sessao_cumpre_as_regras_do_prefixo_Host_Http()
    {
        var cookie = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme).Cookie;

        Assert.StartsWith("__Host-Http-", cookie.Name);
        Assert.True(cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, cookie.SecurePolicy);
        Assert.Null(cookie.Domain);
        Assert.True(string.IsNullOrEmpty(cookie.Path) || cookie.Path == "/");
    }
}
