using LivreWatt.Onboarding.Application.Features.GetMigrationRequest;

namespace LivreWatt.Onboarding.Application.Features.ListMigrationRequests;

// Uma linha da lista: o suficiente para a tela mostrar e abrir o pedido, sem o histórico.
public sealed record MigrationRequestSummary(
    Guid Id,
    string ConsumerUnitCode,
    DateOnly MigrationDate,
    StatusView Status,
    DateTimeOffset UpdatedAt);
