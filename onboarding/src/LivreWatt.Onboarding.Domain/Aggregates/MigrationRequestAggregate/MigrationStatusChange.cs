using LivreWatt.Onboarding.Domain.Actors;

namespace LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;

// Uma linha do histórico do pedido: de qual estado para qual, quando, por quê e por quem.
// Só é criada pelo próprio agregado (construtor internal) e nunca é alterada depois:
// o histórico é uma trilha de auditoria, só recebe linhas novas.
public sealed class MigrationStatusChange
{
    public const int ReasonMaxLength = 500;

    public Guid Id { get; private set; }
    public Guid MigrationRequestId { get; private set; }

    // Nulo na primeira linha: o pedido ainda não tinha estado anterior.
    public MigrationStatus? PreviousStatus { get; private set; }
    public MigrationStatus NewStatus { get; private set; } = null!; // preenchido pelo EF ou pelo construtor
    public DateTimeOffset OccurredAt { get; private set; }
    public string? Reason { get; private set; }
    public string ChangedById { get; private set; } = null!;
    public string ChangedByName { get; private set; } = null!;

    public Actor ChangedBy => new(ChangedById, ChangedByName);

    // Usado só pelo EF Core para reconstruir a linha ao ler do banco.
    private MigrationStatusChange() { }

    internal MigrationStatusChange(
        Guid migrationRequestId,
        MigrationStatus? previousStatus,
        MigrationStatus newStatus,
        DateTimeOffset occurredAt,
        string? reason,
        Actor changedBy)
    {
        Id = Guid.NewGuid();
        MigrationRequestId = migrationRequestId;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        OccurredAt = occurredAt;
        Reason = reason;
        ChangedById = changedBy.Id;
        ChangedByName = changedBy.Name;
    }
}
