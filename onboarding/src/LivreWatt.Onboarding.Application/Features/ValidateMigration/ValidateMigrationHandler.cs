using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;
using LivreWatt.Onboarding.Domain.UnitOfWork;

namespace LivreWatt.Onboarding.Application.Features.ValidateMigration;

// Caso de uso: a distribuidora validou o pedido (Solicitado -> Validado pela distribuidora).
// O handler só orquestra: carrega o pedido, pede ao agregado para mudar (é ele que conhece
// as regras e recusa o que não pode) e grava. Se outra operação mudou o pedido no meio do
// caminho, a gravação falha com ConcurrencyConflictException.
public sealed class ValidateMigrationHandler(
    IMigrationRequestRepository requests,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ICurrentUser currentUser) : ICommandHandler<ValidateMigrationCommand>
{
    public async Task Handle(ValidateMigrationCommand command, CancellationToken ct = default)
    {
        var request = await requests.GetByIdAsync(command.MigrationId, ct)
            ?? throw new NotFoundException($"Pedido de migração {command.MigrationId} não encontrado.");

        request.ValidateByDistributor(clock.GetUtcNow(), currentUser.Actor);

        await unitOfWork.SaveChangesAsync(ct);
    }
}
