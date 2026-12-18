using System.Net;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace LivreWatt.ApiGateway.Tests;

public sealed class ErrorHandlingTests
{
    private const string Interno = "detalhe-interno C:\\servidor\\segredo.config";

    // O Keycloak fora do ar no login é o caso real de exceção não tratada no gateway.
    private sealed class FailingConfiguration : IConfigurationManager<OpenIdConnectConfiguration>
    {
        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel)
            => throw new InvalidOperationException(Interno);

        public void RequestRefresh() { }
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Erro_nao_tratado_sai_sem_detalhes_internos(string environment)
    {
        using var factory = new GatewayFactory().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureTestServices(services =>
                services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
                {
                    options.Configuration = null;
                    options.ConfigurationManager = new FailingConfiguration();
                }));
        });

        var response = await factory.CreateClient().GetAsync("/bff/login");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("detalhe-interno", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain(" at ", body);
    }
}
