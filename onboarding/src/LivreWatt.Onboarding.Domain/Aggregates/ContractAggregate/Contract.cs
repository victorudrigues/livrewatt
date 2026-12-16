using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Domain.Aggregates.ContractAggregate;

// Contrato de fornecimento de energia de uma unidade consumidora.
// O volume é em MW médio, a unidade usada no mercado livre: multiplicado pelas horas
// do período dá a energia contratada, base da apuração de consumo mais adiante.
public sealed class Contract
{
    public Guid Id { get; private set; }
    public string ConsumerUnitCode { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal ContractedAverageMw { get; private set; }
    public decimal PricePerMwh { get; private set; }

    private Contract(
        Guid id,
        string consumerUnitCode,
        DateOnly startDate,
        DateOnly endDate,
        decimal contractedAverageMw,
        decimal pricePerMwh)
    {
        Id = id;
        ConsumerUnitCode = consumerUnitCode;
        StartDate = startDate;
        EndDate = endDate;
        ContractedAverageMw = contractedAverageMw;
        PricePerMwh = pricePerMwh;
    }

    // Regras que dependem só dos dados do próprio contrato. A regra que olha os outros
    // contratos da unidade (um vigente por vez) precisa do banco e fica no caso de uso.
    public static Contract Create(
        string consumerUnitCode,
        DateOnly startDate,
        DateOnly endDate,
        decimal contractedAverageMw,
        decimal pricePerMwh)
    {
        if (string.IsNullOrWhiteSpace(consumerUnitCode))
            throw new DomainException("Informe a unidade consumidora.");

        if (endDate < startDate)
            throw new DomainException("O fim do contrato não pode ser anterior ao início.");

        if (contractedAverageMw <= 0)
            throw new DomainException("O volume contratado deve ser maior que zero.");

        if (pricePerMwh <= 0)
            throw new DomainException("O preço por MWh deve ser maior que zero.");

        return new Contract(
            Guid.NewGuid(),
            consumerUnitCode.Trim(),
            startDate,
            endDate,
            contractedAverageMw,
            pricePerMwh);
    }
}
