using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Infra.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data.Repositories;

public sealed class MigrationRequestRepository(OnboardingDbContext db)
    : Repository<MigrationRequest>(db), IMigrationRequestRepository
{
    public Task<bool> ExistsOpenForUnitAsync(string consumerUnitCode, CancellationToken ct = default)
        => Set.AnyAsync(x => x.ConsumerUnitCode == consumerUnitCode
            && x.Status != MigrationStatus.Rejected
            && x.Status != MigrationStatus.Cancelled, ct);

    // AsNoTracking: é uma consulta, ninguém vai alterar o que voltar daqui.
    public Task<MigrationRequest?> GetByIdWithHistoryAsync(Guid id, CancellationToken ct = default)
        => Set.AsNoTracking()
            .Include(x => x.History)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
}
