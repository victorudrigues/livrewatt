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

    public static MigrationRequest Create(string code, DateOnly date, DateOnly today, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Informe a unidade consumidora.");

        if (date < today.AddDays(90))
            throw new DomainException("A migração exige 90 dias de antecedência.");

        var request = new MigrationRequest(Guid.NewGuid(), code.Trim(), date);
        request._history.Add(new MigrationStatusChange(
            request.Id, previousStatus: null, MigrationStatus.Requested, now, reason: null));

        return request;
    }

    public void ValidateByDistributor(DateTimeOffset now)
        => ChangeTo(MigrationStatus.DistributorValidated, now);

    public void RegisterSignedContract(DateTimeOffset now)
        => ChangeTo(MigrationStatus.ContractSigned, now);

    public void Activate(DateTimeOffset now)
        => ChangeTo(MigrationStatus.Active, now);

    public void Reject(string reason, DateTimeOffset now)
        => ChangeTo(MigrationStatus.Rejected, now, reason);

    public void Cancel(string reason, DateTimeOffset now)
        => ChangeTo(MigrationStatus.Cancelled, now, reason);

    // Único ponto onde o estado muda. Se algo for recusado, nada é alterado:
    // nem o estado, nem o histórico.
    private void ChangeTo(MigrationStatus target, DateTimeOffset now, string? reason = null)
    {
        if (!Status.CanChangeTo(target))
            throw new DomainException(
                $"Não é possível mudar o pedido de {Status.Name} para {target.Name}.");

        if (target.RequiresReason && string.IsNullOrWhiteSpace(reason))
            throw new DomainException(target == MigrationStatus.Rejected
                ? "Informe o motivo da rejeição."
                : "Informe o motivo do cancelamento.");

        _history.Add(new MigrationStatusChange(Id, Status, target, now, reason?.Trim()));
        Status = target;
    }
}
