using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;

// Acordo comercial de fornecimento de energia de uma unidade consumidora: as condições
// livremente pactuadas com o cliente (período, volume e preço). Não é o CCV, o instrumento
// de representação assinado na CCEE, que é tratado pelo pedido de migração.
// O volume é em MW médio, a unidade usada no mercado livre: multiplicado pelas horas
// do período dá a energia contratada, base da apuração de consumo mais adiante.
public sealed class CommercialAgreement
{
    public Guid Id { get; private set; }
    public string ConsumerUnitCode { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal ContractedAverageMw { get; private set; }
    public decimal PricePerMwh { get; private set; }
    public string CreatedById { get; private set; }
    public string CreatedByName { get; private set; }

    // Usado só pelo EF Core ao reconstruir o acordo a partir do banco.
    private CommercialAgreement()
    {
        ConsumerUnitCode = null!;
        CreatedById = null!;
        CreatedByName = null!;
    }

    private CommercialAgreement(
        Guid id,
        string consumerUnitCode,
        DateOnly startDate,
        DateOnly endDate,
        decimal contractedAverageMw,
        decimal pricePerMwh,
        Actor createdBy)
    {
        Id = id;
        ConsumerUnitCode = consumerUnitCode;
        StartDate = startDate;
        EndDate = endDate;
        ContractedAverageMw = contractedAverageMw;
        PricePerMwh = pricePerMwh;
        CreatedById = createdBy.Id;
        CreatedByName = createdBy.Name;
    }

    // Regras que dependem só dos dados do próprio acordo. A regra que olha os outros
    // acordos da unidade (um vigente por vez) precisa do banco e fica no caso de uso.
    public static CommercialAgreement Create(
        string consumerUnitCode,
        DateOnly startDate,
        DateOnly endDate,
        decimal contractedAverageMw,
        decimal pricePerMwh,
        Actor createdBy)
    {
        if (string.IsNullOrWhiteSpace(consumerUnitCode))
            throw new DomainException("Informe a unidade consumidora.");

        if (endDate < startDate)
            throw new DomainException("O fim do acordo comercial não pode ser anterior ao início.");

        if (contractedAverageMw <= 0)
            throw new DomainException("O volume contratado deve ser maior que zero.");

        if (pricePerMwh <= 0)
            throw new DomainException("O preço por MWh deve ser maior que zero.");

        return new CommercialAgreement(
            Guid.NewGuid(),
            consumerUnitCode.Trim(),
            startDate,
            endDate,
            contractedAverageMw,
            pricePerMwh,
            createdBy);
    }
}
