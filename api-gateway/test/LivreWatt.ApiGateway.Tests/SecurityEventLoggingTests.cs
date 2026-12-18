using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace LivreWatt.ApiGateway.Tests;

public sealed class SecurityEventLoggingTests
{
    private sealed class Captured : ILoggerProvider
    {
        public readonly ConcurrentQueue<(EventId Id, string Message)> Entries = new();
        public ILogger CreateLogger(string categoryName) => new Logger(this);
        public void Dispose() { }

        private sealed class Logger(Captured owner) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> format)
                => owner.Entries.Enqueue((id, format(state, ex)));
        }
    }

    [Fact]
    public async Task Recusas_de_acesso_viram_evento_de_log_sem_a_query_string()
    {
        var logs = new Captured();
        using var factory = new GatewayFactory().WithWebHostBuilder(b => b.ConfigureLogging(l => l.AddProvider(logs)));
        var client = factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/onboarding/migrations?sid=nao-pode-ir-para-o-log");
        request.Headers.Add("X-CSRF", "1");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);

        var entry = Assert.Single(logs.Entries, e => e.Id.Id == 4001);
        Assert.Contains("401", entry.Message);
        Assert.Contains("/api/onboarding/migrations", entry.Message);
        Assert.Contains("anônimo", entry.Message);
        Assert.DoesNotContain("nao-pode-ir-para-o-log", entry.Message);
    }

    [Fact]
    public async Task Pergunta_de_quem_esta_logado_sem_sessao_nao_gera_evento()
    {
        var logs = new Captured();
        using var factory = new GatewayFactory().WithWebHostBuilder(b => b.ConfigureLogging(l => l.AddProvider(logs)));
        var request = new HttpRequestMessage(HttpMethod.Get, "/bff/user");
        request.Headers.Add("X-CSRF", "1");

        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().SendAsync(request)).StatusCode);

        Assert.DoesNotContain(logs.Entries, e => e.Id.Id == 4001);
    }

    [Fact]
    public async Task Resposta_de_sucesso_nao_gera_evento()
    {
        var logs = new Captured();
        using var factory = new GatewayFactory().WithWebHostBuilder(b => b.ConfigureLogging(l => l.AddProvider(logs)));

        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().GetAsync("/health")).StatusCode);

        Assert.DoesNotContain(logs.Entries, e => e.Id.Id == 4001);
    }
}
