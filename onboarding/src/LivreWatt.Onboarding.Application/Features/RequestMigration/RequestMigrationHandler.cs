using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;
using LivreWatt.Onboarding.Domain.UnitOfWork;
using LivreWatt.Onboarding.IntegrationEvents;
using Rebus.Bus;

namespace LivreWatt.Onboarding.Application.Features.RequestMigration;

public sealed class RequestMigrationHandler(
    IMigrationRequestRepository repository,
    IUnitOfWork unitOfWork,
    IBus bus,
    TimeProvider clock,
    ICurrentUser currentUser) : ICommandHandler<RequestMigrationCommand, Guid>
{
    public async Task<Guid> Handle(RequestMigrationCommand command, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var request = MigrationRequest.Create(
            command.ConsumerUnitCode, command.MigrationDate, today, clock.GetUtcNow(), currentUser.Actor);

        // Só pedidos em aberto bloqueiam: depois de rejeitado ou cancelado, a unidade pode pedir de novo.
        if (await repository.ExistsOpenForUnitAsync(request.ConsumerUnitCode, ct))
            throw new DomainException("Já existe um pedido de migração em aberto para esta unidade consumidora.");

        // O pedido e o evento são gravados juntos: ou os dois existem, ou nenhum.
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            repository.Add(request);
            await bus.Publish(new MigrationRequested(
                request.Id, request.ConsumerUnitCode, request.MigrationDate));
        }, ct);

        return request.Id;
    }
}
