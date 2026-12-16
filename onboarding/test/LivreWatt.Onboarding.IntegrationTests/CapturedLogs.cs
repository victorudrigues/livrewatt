using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace LivreWatt.Onboarding.IntegrationTests;

// Guarda as mensagens de log da API para o teste conferir o que o consumidor decidiu
// (por exemplo, "já processei este evento"), já que ignorar uma mensagem não deixa rastro no banco.
public sealed class CapturedLogs
{
    private readonly ConcurrentQueue<string> _messages = new();

    public void Add(string message) => _messages.Enqueue(message);

    public bool Contains(string text)
        => _messages.Any(m => m.Contains(text, StringComparison.Ordinal));
}

internal sealed class CapturingLoggerProvider(CapturedLogs logs) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new CapturingLogger(logs);

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(CapturedLogs logs) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => logs.Add(formatter(state, exception));
    }
}
