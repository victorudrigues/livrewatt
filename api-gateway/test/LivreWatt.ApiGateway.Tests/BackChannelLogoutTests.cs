using System.Net;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LivreWatt.ApiGateway.Tests;

public sealed class BackChannelLogoutTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    private const string LogoutEvent = "http://schemas.openid.net/event/backchannel-logout";

    private static string LogoutToken(
        string? sid = "sessao-1",
        string? sub = "usuario-1",
        string audience = GatewayFactory.ClientId,
        bool withEvent = true,
        bool withNonce = false,
        SecurityKey? key = null)
    {
        var claims = new Dictionary<string, object> { ["jti"] = Guid.NewGuid().ToString() };
        if (sid is not null) claims["sid"] = sid;
        if (sub is not null) claims["sub"] = sub;
        if (withEvent) claims["events"] = new Dictionary<string, object> { [LogoutEvent] = new Dictionary<string, object>() };
        if (withNonce) claims["nonce"] = "abc";

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = GatewayFactory.Issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = DateTime.UtcNow,
            Expires = DateTime.UtcNow.AddMinutes(2),
            SigningCredentials = new SigningCredentials(key ?? GatewayFactory.SigningKey, SecurityAlgorithms.RsaSha256)
        });
    }

    private Task<HttpResponseMessage> PostLogout(string token) => PostLogout(factory, token);

    private static async Task<HttpResponseMessage> PostLogout(GatewayFactory gateway, string token)
        => await gateway.CreateNonRedirectingClient().PostAsync("/bff/backchannel-logout",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["logout_token"] = token }));

    private Task<HttpStatusCode> CallUser(string cookie) => CallUser(factory, cookie);

    private static async Task<HttpStatusCode> CallUser(GatewayFactory gateway, string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/bff/user");
        request.Headers.Add("X-CSRF", "1");
        request.Headers.Add("Cookie", cookie);
        return (await gateway.CreateNonRedirectingClient().SendAsync(request)).StatusCode;
    }

    [Fact]
    public async Task Logout_do_Keycloak_derruba_a_sessao_na_proxima_requisicao()
    {
        var sid = Guid.NewGuid().ToString();
        var cookie = TestSession.Cookie(factory, sub: "usuario-a", sid: sid);
        var outra = TestSession.Cookie(factory, sub: "usuario-a", sid: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, await CallUser(cookie));

        var response = await PostLogout(LogoutToken(sid: sid, sub: "usuario-a"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal(HttpStatusCode.Unauthorized, await CallUser(cookie));
        // Com sid, só aquela sessão cai: o mesmo usuário em outro navegador continua.
        Assert.Equal(HttpStatusCode.OK, await CallUser(outra));
    }

    [Fact]
    public async Task Login_novo_com_o_mesmo_sid_depois_do_encerramento_continua_valendo()
    {
        // O Keycloak 26 pode devolver o mesmo sid ao login seguinte no mesmo navegador.
        var sid = Guid.NewGuid().ToString();
        var antiga = TestSession.Cookie(factory, sub: "usuario-b", sid: sid, issuedUtc: DateTimeOffset.UtcNow.AddMinutes(-5));
        Assert.Equal(HttpStatusCode.OK, (await PostLogout(LogoutToken(sid: sid, sub: "usuario-b"))).StatusCode);

        var nova = TestSession.Cookie(factory, sub: "usuario-b", sid: sid, issuedUtc: DateTimeOffset.UtcNow.AddSeconds(2));

        Assert.Equal(HttpStatusCode.Unauthorized, await CallUser(antiga));
        Assert.Equal(HttpStatusCode.OK, await CallUser(nova));
    }

    [Fact]
    public async Task Logout_so_com_sub_derruba_as_sessoes_abertas_do_usuario()
    {
        var sub = Guid.NewGuid().ToString();
        var cookie = TestSession.Cookie(factory, sub: sub, sid: "qualquer", issuedUtc: DateTimeOffset.UtcNow.AddMinutes(-5));

        Assert.Equal(HttpStatusCode.OK, (await PostLogout(LogoutToken(sid: null, sub: sub))).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, await CallUser(cookie));
    }

    public static TheoryData<string, string> TokensInvalidos => new()
    {
        { "assinado por outra chave", LogoutToken(key: new RsaSecurityKey(System.Security.Cryptography.RSA.Create(2048)) { KeyId = "outra" }) },
        { "para outro cliente", LogoutToken(audience: "outro-cliente") },
        { "sem o evento de logout", LogoutToken(withEvent: false) },
        { "com nonce (ID token)", LogoutToken(withNonce: true) },
        { "sem sid nem sub", LogoutToken(sid: null, sub: null) },
        { "sem assinatura", new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = GatewayFactory.Issuer, Audience = GatewayFactory.ClientId,
                Claims = new Dictionary<string, object> { ["sid"] = "s", ["events"] = new Dictionary<string, object> { [LogoutEvent] = new Dictionary<string, object>() } },
                Expires = DateTime.UtcNow.AddMinutes(2)
            }) },
        { "não é JWT", "isto-nao-e-um-token" },
    };

    [Theory]
    [MemberData(nameof(TokensInvalidos))]
    public async Task Logout_token_invalido_e_recusado_e_nao_derruba_ninguem(string caso, string token)
    {
        // Gateway próprio por caso: um token aceito por engano não contamina os outros casos.
        using var gateway = new GatewayFactory();
        var cookie = TestSession.Cookie(gateway, sub: "usuario-1", sid: "sessao-1");

        var response = await PostLogout(gateway, token);

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, caso);
        Assert.Equal(HttpStatusCode.OK, await CallUser(gateway, cookie));
    }

    [Fact]
    public async Task Requisicao_sem_formulario_e_recusada()
        => Assert.Equal(HttpStatusCode.BadRequest,
            (await factory.CreateNonRedirectingClient().PostAsync("/bff/backchannel-logout", new StringContent("{}"))).StatusCode);
}
