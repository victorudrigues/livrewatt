using LivreWatt.Onboarding.Domain.Aggregates.ContractAggregate;
using LivreWatt.Onboarding.Infra.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data.Repositories;

public sealed class ContractRepository(OnboardingDbContext db)
    : Repository<Contract>(db), IContractRepository
{
    public Task<bool> HasOverlappingAsync(
        string consumerUnitCode, DateOnly startDate, DateOnly endDate, CancellationToken ct = default)
        => Set.AnyAsync(
            x => x.ConsumerUnitCode == consumerUnitCode
                 && x.StartDate <= endDate
                 && x.EndDate >= startDate,
            ct);
}
