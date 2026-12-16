namespace LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;

public interface IMigrationRequestRepository : IRepository<MigrationRequest>
{
    // "Em aberto" é qualquer pedido que ainda vale: todos os estados, menos Rejeitado e Cancelado.
    // Esses dois liberam a unidade para um novo pedido.
    Task<bool> ExistsOpenForUnitAsync(string consumerUnitCode, CancellationToken ct = default);

    // Leitura com o histórico carregado, sem rastreamento: serve só para consulta.
    // Quem vai mudar o pedido usa GetByIdAsync, que devolve a entidade rastreada.
    Task<MigrationRequest?> GetByIdWithHistoryAsync(Guid id, CancellationToken ct = default);

    // Lista para consulta, sem rastreamento e com o histórico (a data da última mudança sai dele).
    // Do alterado mais recentemente para o mais antigo, até o limite informado.
    Task<IReadOnlyList<MigrationRequest>> ListAsync(
        MigrationStatus? status, int take, CancellationToken ct = default);
}
