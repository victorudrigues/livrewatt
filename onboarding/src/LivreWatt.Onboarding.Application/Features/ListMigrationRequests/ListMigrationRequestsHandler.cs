using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.GetMigrationRequest;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Application.Features.ListMigrationRequests;

// Consulta: lista os pedidos, do alterado mais recentemente para o mais antigo.
// O limite protege a API e a tela enquanto não há paginação.
public sealed class ListMigrationRequestsHandler(IMigrationRequestRepository requests)
    : IQueryHandler<ListMigrationRequestsQuery, IReadOnlyList<MigrationRequestSummary>>
{
    private const int MaxItems = 200;

    public async Task<IReadOnlyList<MigrationRequestSummary>> Handle(
        ListMigrationRequestsQuery query, CancellationToken ct = default)
    {
        MigrationStatus? status = null;
        if (query.StatusId is { } id)
            status = MigrationStatus.List().FirstOrDefault(x => x.Id == id)
                ?? throw new DomainException($"Estado de pedido inválido: {id}.");

        var items = await requests.ListAsync(status, MaxItems, ct);

        return items
            .Select(request => new MigrationRequestSummary(
                request.Id,
                request.ConsumerUnitCode,
                request.MigrationDate,
                new StatusView(request.Status.Id, request.Status.Name),
                request.History.Max(change => change.OccurredAt)))
            .ToList();
    }
}
