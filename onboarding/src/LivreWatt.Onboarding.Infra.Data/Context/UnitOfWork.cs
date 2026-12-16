using LivreWatt.Onboarding.Domain.Exceptions;
using LivreWatt.Onboarding.Domain.UnitOfWork;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Rebus.Config.Outbox;
using Rebus.Transport;

namespace LivreWatt.Onboarding.Infra.Data.Context;

public sealed class UnitOfWork(OnboardingDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default) => SaveAsync(ct);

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
        await SaveAsync(ct);

        await scope.CompleteAsync();
        await transaction.CommitAsync(ct);
    }

    // O EF Core compara a coluna rowversion na hora do UPDATE. Se outra operação mudou a linha
    // depois da leitura, nenhuma linha é afetada e ele lança DbUpdateConcurrencyException.
    // Convertemos para uma exceção nossa, para a API responder 409 sem conhecer o EF Core.
    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(
                "O registro foi alterado por outra operação. Consulte o estado atual e tente novamente.", ex);
        }
    }
}
