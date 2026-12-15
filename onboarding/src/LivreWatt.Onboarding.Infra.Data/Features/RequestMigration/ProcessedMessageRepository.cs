using LivreWatt.Onboarding.Domain;
using LivreWatt.Onboarding.Infra.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data.Features.RequestMigration;

public sealed class ProcessedMessageRepository(OnboardingDbContext db) : IProcessedMessageRepository
{
    public Task<bool> ExistsAsync(Guid messageId, CancellationToken ct = default)
        => db.ProcessedMessages.AnyAsync(x => x.Id == messageId, ct);

    public void Add(Guid messageId, DateTimeOffset processedAt)
        => db.ProcessedMessages.Add(new ProcessedMessage { Id = messageId, ProcessedAt = processedAt });
}
