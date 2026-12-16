using LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;
using LivreWatt.Onboarding.Infra.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data.Repositories;

public sealed class CommercialAgreementRepository(OnboardingDbContext db)
    : Repository<CommercialAgreement>(db), ICommercialAgreementRepository
{
    public Task<bool> HasOverlappingAsync(
        string consumerUnitCode, DateOnly startDate, DateOnly endDate, CancellationToken ct = default)
        => Set.AnyAsync(
            x => x.ConsumerUnitCode == consumerUnitCode
                 && x.StartDate <= endDate
                 && x.EndDate >= startDate,
            ct);
}
