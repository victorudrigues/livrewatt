using LivreWatt.Onboarding.Domain.Aggregates.ContractAggregate;
using LivreWatt.Onboarding.Infra.Data.Context;
using LivreWatt.Onboarding.Infra.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data.Features.RegisterContract;

public sealed class ContractRepository(OnboardingDbContext db)
    : Repository<Contract>(db), IContractRepository
{
    // Dois períodos se sobrepõem quando cada um começa antes de o outro terminar.
    public Task<bool> HasOverlappingAsync(
        string consumerUnitCode, DateOnly startDate, DateOnly endDate, CancellationToken ct = default)
        => Set.AnyAsync(
            x => x.ConsumerUnitCode == consumerUnitCode
                 && x.StartDate <= endDate
                 && x.EndDate >= startDate,
            ct);
}
