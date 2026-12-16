namespace LivreWatt.Onboarding.Domain.Inbox;

// Registro das mensagens já tratadas: é o que torna o consumidor idempotente (padrão Inbox).
public interface IProcessedMessageRepository
{
    Task<bool> ExistsAsync(Guid messageId, CancellationToken ct = default);
    void Add(Guid messageId, DateTimeOffset processedAt);
}
