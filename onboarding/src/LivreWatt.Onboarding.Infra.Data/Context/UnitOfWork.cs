using LivreWatt.Onboarding.Domain.UnitOfWork;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Rebus.Config.Outbox;
using Rebus.Transport;

namespace LivreWatt.Onboarding.Infra.Data.Context;

public sealed class UnitOfWork(OnboardingDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // As mensagens publicadas dentro deste escopo vão para a tabela do Outbox,
        // usando a mesma conexão e a mesma transação do EF Core.
        using var scope = new RebusTransactionScope();
        scope.UseOutbox(
            (SqlConnection)db.Database.GetDbConnection(),
            (SqlTransaction)transaction.GetDbTransaction());

        await action();
        await db.SaveChangesAsync(ct);

        await scope.CompleteAsync();
        await transaction.CommitAsync(ct);
    }
}
