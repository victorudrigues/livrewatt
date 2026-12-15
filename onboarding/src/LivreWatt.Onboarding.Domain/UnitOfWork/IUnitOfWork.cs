namespace LivreWatt.Onboarding.Domain.UnitOfWork;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);

    // Executa a ação, grava os dados e registra as mensagens enviadas na mesma transação.
    Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct = default);
}
