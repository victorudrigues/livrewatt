using LivreWatt.Onboarding.Domain.Request;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data;

public sealed class MigrationRequestRepository(OnboardingDbContext db)
    : Repository<MigrationRequest>(db), IMigrationRequestRepository
{
    public Task<bool> ExistsForUnitAsync(string consumerUnitCode, CancellationToken ct = default)
        => Set.AnyAsync(x => x.ConsumerUnitCode == consumerUnitCode, ct);
}
