using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace LivreWatt.ApiGateway.Tests;

public sealed class HardeningTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    [Theory]
    [InlineData("/health")]
    [InlineData("/bff/user")]
    public async Task Toda_resposta_traz_os_cabecalhos_de_seguranca(string path)
    {
        var response = await factory.CreateNonRedirectingClient().GetAsync(path);

        var csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("script-src 'self'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.DoesNotContain("unsafe-inline", csp);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
        Assert.False(response.Headers.Contains("Server"));
    }

    [Fact]
    public async Task Respostas_do_BFF_nao_vao_para_cache()
    {
        var response = await factory.CreateNonRedirectingClient().GetAsync("/bff/user");

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Acima_do_limite_responde_429_com_Retry_After()
    {
        using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:AnonymousPerMinute", "3"));
        var client = limited.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
            statuses.Add((await client.GetAsync("/health")).StatusCode);

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK], statuses.Take(3));
        var rejected = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.True(rejected.Headers.RetryAfter is not null);
    }
}
