using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace LivreWatt.ApiGateway.Tests;

// Gateway real em memória, com a descoberta OIDC estática: o CI não depende do Keycloak.
// O fluxo completo com o Keycloak de verdade é coberto pelo teste de ponta a ponta.
public sealed class GatewayFactory : WebApplicationFactory<Program>
{
    public const string AuthorizationEndpoint = "https://idp.test/realms/livrewatt/protocol/openid-connect/auth";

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
                options.Configuration = configuration;
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            }));
    }

    public HttpClient CreateNonRedirectingClient()
        => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
}
