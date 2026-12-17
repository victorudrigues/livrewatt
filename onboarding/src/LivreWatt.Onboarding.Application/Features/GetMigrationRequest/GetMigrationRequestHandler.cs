using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Application.Features.GetMigrationRequest;

// Consulta: devolve o pedido com o estado atual e o histórico em ordem cronológica.
public sealed class GetMigrationRequestHandler(IMigrationRequestRepository requests)
    : IQueryHandler<GetMigrationRequestQuery, MigrationRequestDetails>
{
    public async Task<MigrationRequestDetails> Handle(
        GetMigrationRequestQuery query, CancellationToken ct = default)
    {
        var request = await requests.GetByIdWithHistoryAsync(query.MigrationId, ct)
            ?? throw new NotFoundException($"Pedido de migração {query.MigrationId} não encontrado.");

        var history = request.History
            .OrderBy(change => change.OccurredAt)
            .Select(change => new StatusChangeView(
                change.PreviousStatus is null ? null : ToView(change.PreviousStatus),
                ToView(change.NewStatus),
                change.OccurredAt,
                change.Reason,
                new ActorView(change.ChangedById, change.ChangedByName)))
            .ToList();

        return new MigrationRequestDetails(
            request.Id, request.ConsumerUnitCode, request.MigrationDate, ToView(request.Status), history);
    }

    private static StatusView ToView(MigrationStatus status) => new(status.Id, status.Name);
}
