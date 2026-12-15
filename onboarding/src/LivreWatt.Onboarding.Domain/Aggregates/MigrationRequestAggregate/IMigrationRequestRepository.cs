namespace LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;

public interface IMigrationRequestRepository : IRepository<MigrationRequest>
{
    Task<bool> ExistsForUnitAsync(string consumerUnitCode, CancellationToken ct = default);
}
