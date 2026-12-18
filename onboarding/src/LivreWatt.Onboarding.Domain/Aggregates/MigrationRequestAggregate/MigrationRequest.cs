using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.ConsumerUnits;
using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;

public sealed class MigrationRequest
{
    private readonly List<MigrationStatusChange> _history = [];

    public Guid Id { get; private set; }
    public string ConsumerUnitCode { get; private set; }
    public DateOnly MigrationDate { get; private set; }
    public MigrationStatus Status { get; private set; }

    // Só leitura por fora: quem quiser mudar o estado chama um método de negócio.
    public IReadOnlyCollection<MigrationStatusChange> History => _history;

    private MigrationRequest(Guid id, string consumerUnitCode, DateOnly migrationDate)
    {
        Id = id;
        ConsumerUnitCode = consumerUnitCode;
        MigrationDate = migrationDate;
        Status = MigrationStatus.Requested;
    }

    public static MigrationRequest Create(string code, DateOnly date, DateOnly today, DateTimeOffset now, Actor requestedBy)
    {
        var consumerUnitCode = ConsumerUnitCodeRule.Normalize(code);

        if (date < today.AddDays(90))
            throw new DomainException("A migração exige 90 dias de antecedência.");

        var request = new MigrationRequest(Guid.NewGuid(), consumerUnitCode, date);
        request._history.Add(new MigrationStatusChange(
            request.Id, previousStatus: null, MigrationStatus.Requested, now, reason: null, requestedBy));

        return request;
    }

    public void ValidateByDistributor(DateTimeOffset now, Actor by)
        => ChangeTo(MigrationStatus.DistributorValidated, now, by);

    public void RegisterSignedContract(DateTimeOffset now, Actor by)
        => ChangeTo(MigrationStatus.ContractSigned, now, by);

    public void Activate(DateTimeOffset now, Actor by)
        => ChangeTo(MigrationStatus.Active, now, by);

    public void Reject(string reason, DateTimeOffset now, Actor by)
        => ChangeTo(MigrationStatus.Rejected, now, by, reason);

    public void Cancel(string reason, DateTimeOffset now, Actor by)
        => ChangeTo(MigrationStatus.Cancelled, now, by, reason);

    // Único ponto onde o estado muda. Se algo for recusado, nada é alterado:
    // nem o estado, nem o histórico.
    private void ChangeTo(MigrationStatus target, DateTimeOffset now, Actor by, string? reason = null)
    {
        if (!Status.CanChangeTo(target))
            throw new DomainException(
                $"Não é possível mudar o pedido de {Status.Name} para {target.Name}.");

        if (target.RequiresReason && string.IsNullOrWhiteSpace(reason))
            throw new DomainException(target == MigrationStatus.Rejected
                ? "Informe o motivo da rejeição."
                : "Informe o motivo do cancelamento.");

        if (reason?.Trim().Length > MigrationStatusChange.ReasonMaxLength)
            throw new DomainException($"O motivo tem no máximo {MigrationStatusChange.ReasonMaxLength} caracteres.");

        _history.Add(new MigrationStatusChange(Id, Status, target, now, reason?.Trim(), by));
        Status = target;
    }
}
