using System.Net;
using System.Web;

namespace LivreWatt.ApiGateway.Tests;

public sealed class BffEndpointTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    private HttpClient Client() => factory.CreateNonRedirectingClient();

    private static HttpRequestMessage Ajax(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-CSRF", "1");
        return request;
    }

    [Fact]
    public async Task Sem_sessao_o_usuario_responde_401()
        => Assert.Equal(HttpStatusCode.Unauthorized, (await Client().SendAsync(Ajax(HttpMethod.Get, "/bff/user"))).StatusCode);

    [Theory]
    [InlineData("/bff/user")]
    [InlineData("/api/onboarding/migrations")]
    public async Task Chamada_de_script_sem_cabecalho_anti_CSRF_e_recusada(string path)
        => Assert.Equal(HttpStatusCode.BadRequest, (await Client().GetAsync(path)).StatusCode);

    [Theory]
    [InlineData("/signin-oidc")]
    [InlineData("/signin-oidc?code=reaproveitado&state=vencido")]
    [InlineData("/signin-oidc?error=access_denied")]
    public async Task Retorno_do_login_invalido_volta_para_a_entrada_com_aviso(string path)
    {
        var response = await Client().GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/?acesso=falhou", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task API_sem_sessao_responde_401_e_nao_redireciona_ao_login()
    {
        var response = await Client().SendAsync(Ajax(HttpMethod.Get, "/api/onboarding/migrations"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Login_redireciona_ao_provedor_com_PKCE_e_sem_segredo_na_URL()
    {
        var response = await Client().GetAsync("/bff/login?returnUrl=%2Fmigrations");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!;
        Assert.StartsWith(GatewayFactory.AuthorizationEndpoint, location.ToString());

        var query = HttpUtility.ParseQueryString(location.Query);
        Assert.Equal("livrewatt-gateway", query["client_id"]);
        Assert.Equal("code", query["response_type"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.False(string.IsNullOrEmpty(query["code_challenge"]));
        Assert.EndsWith("/signin-oidc", query["redirect_uri"]);
        Assert.DoesNotContain("segredo-de-teste", location.ToString());
        Assert.Null(query["client_secret"]);
    }

    [Fact]
    public async Task Logout_sem_sessao_volta_para_o_inicio()
    {
        var response = await Client().GetAsync("/bff/logout?sid=qualquer");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Health_e_publico()
        => Assert.Equal(HttpStatusCode.OK, (await Client().GetAsync("/health")).StatusCode);
}
