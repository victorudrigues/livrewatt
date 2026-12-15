using LivreWatt.Onboarding.Domain;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data;

public sealed class ProcessedMessageRepository(OnboardingDbContext db) : IProcessedMessageRepository
{
    public Task<bool> ExistsAsync(Guid messageId, CancellationToken ct = default)
        => db.ProcessedMessages.AnyAsync(x => x.Id == messageId, ct);

    public void Add(Guid messageId, DateTimeOffset processedAt)
        => db.ProcessedMessages.Add(new ProcessedMessage { Id = messageId, ProcessedAt = processedAt });
}
