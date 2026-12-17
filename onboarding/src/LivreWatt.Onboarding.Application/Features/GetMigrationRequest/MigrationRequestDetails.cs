namespace LivreWatt.Onboarding.Application.Features.GetMigrationRequest;

// Modelo de leitura: o que a tela precisa ver, sem expor o agregado. O estado vai com o
// número (estável, é o que o banco guarda) e o nome (o rótulo para mostrar ao usuário).
public sealed record StatusView(int Id, string Name);

public sealed record ActorView(string Id, string Name);

public sealed record StatusChangeView(
    StatusView? PreviousStatus,
    StatusView NewStatus,
    DateTimeOffset OccurredAt,
    string? Reason,
    ActorView ChangedBy);

public sealed record MigrationRequestDetails(
    Guid Id,
    string ConsumerUnitCode,
    DateOnly MigrationDate,
    StatusView Status,
    IReadOnlyList<StatusChangeView> History);
