using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace LivreWatt.ApiGateway.Tests;

// Gateway real em memória, com a descoberta OIDC estática: o CI não depende do Keycloak.
// O fluxo completo com o Keycloak de verdade é coberto pelo teste de ponta a ponta.
public sealed class GatewayFactory : WebApplicationFactory<Program>
{
    public const string AuthorizationEndpoint = "https://idp.test/realms/livrewatt/protocol/openid-connect/auth";
    public const string Issuer = "https://idp.test/realms/livrewatt";
    public const string ClientId = "livrewatt-gateway";

    // Chave do "realm" de teste: assina os logout tokens que os testes enviam.
    public static readonly RsaSecurityKey SigningKey = new(System.Security.Cryptography.RSA.Create(2048)) { KeyId = "chave-de-teste" };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Oidc:Authority", "https://idp.test/realms/livrewatt");
        builder.UseSetting("Oidc:ClientSecret", "segredo-de-teste");
        builder.UseSetting("ReverseProxy:Clusters:onboarding:Destinations:primary:Address", "http://127.0.0.1:9/");

        builder.ConfigureTestServices(services =>
            services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration
                {
                    Issuer = "https://idp.test/realms/livrewatt",
                    AuthorizationEndpoint = AuthorizationEndpoint,
                    TokenEndpoint = "https://idp.test/realms/livrewatt/protocol/openid-connect/token",
                    EndSessionEndpoint = "https://idp.test/realms/livrewatt/protocol/openid-connect/logout"
                };
                configuration.SigningKeys.Add(SigningKey);
                options.Configuration = configuration;
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            }));
    }

    public HttpClient CreateNonRedirectingClient()
        => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
}
