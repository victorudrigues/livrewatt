namespace LivreWatt.Onboarding.Domain;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}
