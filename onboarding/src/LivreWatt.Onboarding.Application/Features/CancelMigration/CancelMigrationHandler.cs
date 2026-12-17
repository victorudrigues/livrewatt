using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;
using LivreWatt.Onboarding.Domain.UnitOfWork;

namespace LivreWatt.Onboarding.Application.Features.CancelMigration;

// Caso de uso: o pedido foi cancelado, com motivo (sai de Solicitado, Validado pela distribuidora ou CCV assinado).
// O handler só orquestra: carrega o pedido, pede ao agregado para mudar (é ele que conhece
// as regras e recusa o que não pode) e grava. Se outra operação mudou o pedido no meio do
// caminho, a gravação falha com ConcurrencyConflictException.
public sealed class CancelMigrationHandler(
    IMigrationRequestRepository requests,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ICurrentUser currentUser) : ICommandHandler<CancelMigrationCommand>
{
    public async Task Handle(CancelMigrationCommand command, CancellationToken ct = default)
    {
        var request = await requests.GetByIdAsync(command.MigrationId, ct)
            ?? throw new NotFoundException($"Pedido de migração {command.MigrationId} não encontrado.");

        request.Cancel(command.Reason, clock.GetUtcNow(), currentUser.Actor);

        await unitOfWork.SaveChangesAsync(ct);
    }
}
