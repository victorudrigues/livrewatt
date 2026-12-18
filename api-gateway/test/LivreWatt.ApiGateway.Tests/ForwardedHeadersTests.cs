using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace LivreWatt.ApiGateway.Tests;

public sealed class ForwardedHeadersTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    private const string TrustedProxy = "10.0.0.2";

    [Fact]
    public async Task Proxy_confiavel_com_https_gera_redirect_uri_https()
    {
        var location = await LoginRedirectFrom(TrustedProxy);

        Assert.Contains("redirect_uri=https%3A%2F%2Flocalhost%2Fsignin-oidc", location);
    }

    [Fact]
    public async Task Proxy_desconhecido_e_ignorado()
    {
        var location = await LoginRedirectFrom("203.0.113.7");

        Assert.Contains("redirect_uri=http%3A%2F%2Flocalhost%2Fsignin-oidc", location);
    }

    private async Task<string> LoginRedirectFrom(string remoteIp)
    {
        var client = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ForwardedHeaders:KnownProxies:0", TrustedProxy);
            // O TestServer não tem conexão de rede: o filtro faz o papel do IP de quem chegou.
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IStartupFilter>(new RemoteIpStartupFilter(IPAddress.Parse(remoteIp))));
        }).CreateClient(new() { AllowAutoRedirect = false });

        using var request = new HttpRequestMessage(HttpMethod.Get, "/bff/login?returnUrl=%2Fmigrations");
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", "198.51.100.20");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.Location!.ToString();
    }

    private sealed class RemoteIpStartupFilter(IPAddress remoteIp) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = remoteIp;
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
