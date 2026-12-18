using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.ConsumerUnits;
using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;

// Acordo comercial de fornecimento de energia de uma unidade consumidora: as condições
// livremente pactuadas com o cliente (período, volume e preço). Não é o CCV, o instrumento
// de representação assinado na CCEE, que é tratado pelo pedido de migração.
// O volume é em MW médio, a unidade usada no mercado livre: multiplicado pelas horas
// do período dá a energia contratada, base da apuração de consumo mais adiante.
public sealed class CommercialAgreement
{
    // Formato das colunas (decimal(18,6) e decimal(18,2)). As regras abaixo usam os mesmos
    // números: valor fora do formato vira 400 aqui, e não estouro ou arredondamento no banco.
    public const int AmountPrecision = 18;
    public const int VolumeScale = 6;
    public const int PriceScale = 2;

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
        var code = ConsumerUnitCodeRule.Normalize(consumerUnitCode);

        if (endDate < startDate)
            throw new DomainException("O fim do acordo comercial não pode ser anterior ao início.");

        if (contractedAverageMw <= 0)
            throw new DomainException("O volume contratado deve ser maior que zero.");

        if (!FitsColumn(contractedAverageMw, VolumeScale))
            throw new DomainException(
                $"O volume contratado tem no máximo {AmountPrecision - VolumeScale} dígitos inteiros e {VolumeScale} casas decimais.");

        if (pricePerMwh <= 0)
            throw new DomainException("O preço por MWh deve ser maior que zero.");

        if (!FitsColumn(pricePerMwh, PriceScale))
            throw new DomainException(
                $"O preço por MWh tem no máximo {AmountPrecision - PriceScale} dígitos inteiros e {PriceScale} casas decimais.");

        return new CommercialAgreement(
            Guid.NewGuid(),
            code,
            startDate,
            endDate,
            contractedAverageMw,
            pricePerMwh,
            createdBy);
    }

    // Cabe em decimal(AmountPrecision, scale): parte inteira menor que 10^(precisão - escala) e
    // nenhuma casa além da escala (1,50 com escala 2 cabe; 1,505 não).
    private static bool FitsColumn(decimal value, int scale)
    {
        var integerLimit = 1m;
        for (var i = 0; i < AmountPrecision - scale; i++)
            integerLimit *= 10;

        return Math.Abs(decimal.Truncate(value)) < integerLimit && decimal.Round(value, scale) == value;
    }
}
