namespace LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;

public interface IMigrationRequestRepository : IRepository<MigrationRequest>
{
    // "Em aberto" é qualquer pedido que ainda vale: todos os estados, menos Rejeitado e Cancelado.
    // Esses dois liberam a unidade para um novo pedido.
    Task<bool> ExistsOpenForUnitAsync(string consumerUnitCode, CancellationToken ct = default);
}
