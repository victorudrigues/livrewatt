using System.Net.Http.Headers;
using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Infra.Data.Context;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Testcontainers.MsSql;
using Testcontainers.RabbitMq;

namespace LivreWatt.Onboarding.IntegrationTests;

// Sobe a infraestrutura de verdade (SQL Server e RabbitMQ em containers descartáveis)
// e a API inteira em memória. Uma instância por coleção de testes: subir containers
// leva alguns segundos, então todos os testes reaproveitam os mesmos.
public sealed class OnboardingApiFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _sql =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private readonly RabbitMqContainer _rabbit =
        new RabbitMqBuilder("rabbitmq:4-management").Build();

    private ApiFactory? _factory;

    public CapturedLogs Logs { get; } = new();

    // Emite tokens assinados com uma chave só destes testes (veja TestTokens).
    public TestTokens Tokens { get; } = new();

    public HttpClient Client { get; private set; } = null!;

    public IServiceProvider Services => _factory!.Services;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_sql.StartAsync(), _rabbit.StartAsync());

        var sqlConnection = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "Onboarding"
        }.ConnectionString;

        // O banco precisa existir antes da API subir: o Rebus cria a tabela do Outbox
        // ao iniciar e conecta nesse banco.
        var options = new DbContextOptionsBuilder<OnboardingDbContext>()
            .UseSqlServer(sqlConnection)
            .Options;

        await using (var db = new OnboardingDbContext(options))
            await db.Database.MigrateAsync();

        // Variáveis de ambiente têm prioridade sobre appsettings e user-secrets.
        // Assim o teste nunca usa o banco ou o broker da máquina de quem roda.
        // O Program.cs lê a configuração antes do host subir, por isso não basta
        // configurar depois que a factory é criada.
        Environment.SetEnvironmentVariable("ConnectionStrings__Sql", sqlConnection);
        Environment.SetEnvironmentVariable("RabbitMq__ConnectionString", _rabbit.GetConnectionString());
        Environment.SetEnvironmentVariable("Authentication__Authority", TestTokens.Issuer);
        Environment.SetEnvironmentVariable("Authentication__Audience", TestTokens.Audience);

        _factory = new ApiFactory(Logs, Tokens);

        // Os testes de fluxo usam o gestor, que pode tudo: eles provam a regra de negócio.
        // Quem pode o quê é provado no AuthorizationFlowTests.
        Client = CreateClient(Tokens.For(LivreWattRoles.Gestor));
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();

        if (_factory is not null)
            await _factory.DisposeAsync();

        await _rabbit.DisposeAsync();
        await _sql.DisposeAsync();
    }

    // Cliente com o token informado no cabeçalho Authorization; null para chamar sem token.
    public HttpClient CreateClient(string? token)
    {
        var client = _factory!.CreateClient();

        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    // Abre um escopo novo a cada consulta, para não reaproveitar entidades em cache
    // do DbContext e sempre ler o que está de fato no banco.
    public async Task<T> QueryAsync<T>(Func<OnboardingDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OnboardingDbContext>();
        return await query(db);
    }

    private sealed class ApiFactory(CapturedLogs logs, TestTokens tokens) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureLogging(l => l.AddProvider(new CapturingLoggerProvider(logs)));

            // O JwtBearer continua validando assinatura, emissor, audiência, validade e algoritmo,
            // e o mapeamento de perfis roda igual. Só a chave pública vem daqui em vez de ser
            // buscada no endereço do provedor: sem ConfigurationManager, o JwtBearer não faz
            // chamada de rede e usa as chaves e o emissor de TokenValidationParameters.
            builder.ConfigureTestServices(services =>
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    options.ConfigurationManager = null;
                    options.TokenValidationParameters.ValidIssuer = TestTokens.Issuer;
                    options.TokenValidationParameters.IssuerSigningKey = tokens.SigningKey;
                }));
        }
    }
}
