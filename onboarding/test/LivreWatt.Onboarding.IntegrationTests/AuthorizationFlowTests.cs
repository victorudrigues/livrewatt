using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using LivreWatt.BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace LivreWatt.Onboarding.IntegrationTests;

// Matriz de autorização: cada endpoint contra anônimo e contra cada perfil, e o token
// contra as falsificações mais comuns. 401 = não sei quem você é; 403 = sei, mas não pode.
[Collection(OnboardingCollection.Name)]
public sealed class AuthorizationFlowTests(OnboardingApiFixture api)
{
    // Endpoint e a política que ele exige.
    public static TheoryData<string, string, string> Endpoints => new()
    {
        { "GET", "/migrations", LivreWattPolicies.CanRead },
        { "GET", $"/migrations/{Guid.NewGuid()}", LivreWattPolicies.CanRead },
        { "POST", "/migrations", LivreWattPolicies.CanOperate },
        { "POST", "/commercial-agreements", LivreWattPolicies.CanOperate },
        { "POST", $"/migrations/{Guid.NewGuid()}/validate", LivreWattPolicies.CanOperate },
        { "POST", $"/migrations/{Guid.NewGuid()}/sign-contract", LivreWattPolicies.CanOperate },
        { "POST", $"/migrations/{Guid.NewGuid()}/activate", LivreWattPolicies.CanOperate },
        { "POST", $"/migrations/{Guid.NewGuid()}/reject", LivreWattPolicies.CanManage },
        { "POST", $"/migrations/{Guid.NewGuid()}/cancel", LivreWattPolicies.CanManage },
    };

    private static readonly Dictionary<string, string[]> AllowedRoles = new()
    {
        [LivreWattPolicies.CanRead] = [LivreWattRoles.Leitura, LivreWattRoles.Operador, LivreWattRoles.Gestor],
        [LivreWattPolicies.CanOperate] = [LivreWattRoles.Operador, LivreWattRoles.Gestor],
        [LivreWattPolicies.CanManage] = [LivreWattRoles.Gestor],
    };

    // Corpo vazio de propósito: quem tem permissão recebe 400 ou 404 (o pedido não existe),
    // nunca 401 ou 403, e nenhum registro é criado no banco compartilhado.
    private async Task<HttpResponseMessage> Send(string method, string path, string? token)
    {
        using var client = api.CreateClient(token);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        if (method == "POST")
            request.Content = JsonContent.Create(new { });

        return await client.SendAsync(request);
    }

    // A política de fallback só exige login: um endpoint novo sem política explícita deixaria
    // o perfil leitura escrever. Estes dois testes falham antes que isso chegue ao main.
    [Fact]
    public void Todo_endpoint_declara_uma_politica_ou_e_publico_de_proposito()
    {
        var withoutPolicy = MappedEndpoints()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .Where(e => !e.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(a => !string.IsNullOrEmpty(a.Policy)))
            .Select(e => e.DisplayName);

        Assert.Empty(withoutPolicy);
    }

    [Fact]
    public void A_matriz_cobre_todos_os_endpoints_protegidos()
    {
        var mapped = MappedEndpoints()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods
                .Select(m => $"{m} {Normalize(e.RoutePattern.RawText!)}") ?? [])
            .Order();

        var inMatrix = Endpoints.Select(row => $"{row[0]} {Normalize((string)row[1])}").Order();

        Assert.Equal(mapped, inMatrix);
    }

    private IEnumerable<RouteEndpoint> MappedEndpoints()
        => api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();

    // "/migrations/{id:guid}/cancel" e "/migrations/<guid>/cancel" viram a mesma chave.
    private static string Normalize(string path)
        => Regex.Replace(Regex.Replace(path.Trim('/'), @"\{[^}]+\}", "{}"), @"[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}", "{}");

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Sem_token_responde_401_com_desafio_Bearer(string method, string path, string policy)
    {
        _ = policy;

        var response = await Send(method, path, token: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Cada_perfil_recebe_403_ou_passa_conforme_a_matriz(string method, string path, string policy)
    {
        foreach (var role in TestTokens.AllRoles)
        {
            var response = await Send(method, path, api.Tokens.For(role));

            if (AllowedRoles[policy].Contains(role))
            {
                Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
                Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
            }
            else
            {
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }
    }

    [Fact]
    public async Task Token_valido_sem_perfil_responde_403()
    {
        var response = await Send("GET", "/migrations", api.Tokens.Create(role: null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Perfil_desconhecido_responde_403()
    {
        var response = await Send("GET", "/migrations", api.Tokens.Create(role: "admin"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Perfil_fora_do_caminho_configurado_nao_vale()
    {
        // Perfil numa claim "roles" de topo, e não em realm_access.roles.
        var token = api.Tokens.Create(role: null, extraClaims: new Dictionary<string, object>
        {
            ["roles"] = new[] { LivreWattRoles.Gestor }
        });

        var response = await Send("GET", "/migrations", token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Token_expirado_responde_401()
        => await AssertRejected(api.Tokens.Create(LivreWattRoles.Gestor, expires: DateTime.UtcNow.AddMinutes(-2)));

    [Fact]
    public async Task Token_de_outra_audiencia_responde_401()
        => await AssertRejected(api.Tokens.Create(LivreWattRoles.Gestor, audience: "outra-api"));

    [Fact]
    public async Task Token_sem_audiencia_responde_401()
        => await AssertRejected(api.Tokens.Create(LivreWattRoles.Gestor, audience: null));

    [Fact]
    public async Task Token_de_outro_emissor_responde_401()
        => await AssertRejected(api.Tokens.Create(LivreWattRoles.Gestor, issuer: "https://evil.example/realms/livrewatt"));

    [Fact]
    public async Task Token_assinado_com_outra_chave_responde_401()
    {
        var otherKey = new RsaSecurityKey(RSA.Create(2048)) { KeyId = api.Tokens.SigningKey.KeyId };

        await AssertRejected(api.Tokens.Create(
            LivreWattRoles.Gestor,
            signingCredentials: new SigningCredentials(otherKey, SecurityAlgorithms.RsaSha256)));
    }

    [Fact]
    public async Task Token_sem_assinatura_responde_401()
        => await AssertRejected(api.Tokens.Create(LivreWattRoles.Gestor, unsigned: true));

    [Fact]
    public async Task Token_HS256_responde_401()
    {
        // Ataque de troca de algoritmo: só RS256 é aceito.
        var symmetric = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

        await AssertRejected(api.Tokens.Create(
            LivreWattRoles.Gestor,
            signingCredentials: new SigningCredentials(symmetric, SecurityAlgorithms.HmacSha256)));
    }

    [Fact]
    public async Task Texto_qualquer_no_lugar_do_token_responde_401()
        => await AssertRejected("isto-nao-e-um-jwt");

    [Fact]
    public async Task Health_responde_sem_token()
    {
        using var client = api.CreateClient(token: null);

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task AssertRejected(string token)
    {
        var response = await Send("GET", "/migrations", token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
