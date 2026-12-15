using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Infra.Data.Context;
using LivreWatt.Onboarding.Infra.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data.Features.RequestMigration;

public sealed class MigrationRequestRepository(OnboardingDbContext db)
    : Repository<MigrationRequest>(db), IMigrationRequestRepository
{
    public Task<bool> ExistsForUnitAsync(string consumerUnitCode, CancellationToken ct = default)
        => Set.AnyAsync(x => x.ConsumerUnitCode == consumerUnitCode, ct);
}
