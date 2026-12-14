using LivreWatt.Onboarding.Domain;

namespace LivreWatt.Onboarding.Infra.Data;

public sealed class UnitOfWork(OnboardingDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
