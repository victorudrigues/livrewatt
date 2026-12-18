using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace LivreWatt.ApiGateway.Tests;

public sealed class SpaHostingTests : IClassFixture<GatewayFactory>, IDisposable
{
    private readonly string _webRoot = Directory.CreateTempSubdirectory("livrewatt-spa-").FullName;
    private readonly HttpClient _client;

    public SpaHostingTests(GatewayFactory factory)
    {
        File.WriteAllText(Path.Combine(_webRoot, "index.html"), "<app-root></app-root>");
        File.WriteAllText(Path.Combine(_webRoot, "main.js"), "console.log('spa');");
        _client = factory.WithWebHostBuilder(b => b.UseWebRoot(_webRoot)).CreateClient(new() { AllowAutoRedirect = false });
    }

    [Fact]
    public async Task Arquivo_do_build_e_servido_como_arquivo_e_nao_como_index()
    {
        var response = await _client.GetAsync("/main.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/javascript", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/migrations/123")]
    public async Task Rotas_do_Angular_recebem_o_index(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/api/onboarding/nao-existe")]
    [InlineData("/bff/nao-existe")]
    public async Task Api_e_bff_nunca_caem_no_index(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.NotEqual("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    public void Dispose()
    {
        _client.Dispose();
        Directory.Delete(_webRoot, recursive: true);
    }
}
