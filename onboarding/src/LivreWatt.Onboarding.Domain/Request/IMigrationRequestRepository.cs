namespace LivreWatt.Onboarding.Domain.Request;

public interface IMigrationRequestRepository : IRepository<MigrationRequest>
{
    Task<bool> ExistsForUnitAsync(string consumerUnitCode, CancellationToken ct = default);
}
