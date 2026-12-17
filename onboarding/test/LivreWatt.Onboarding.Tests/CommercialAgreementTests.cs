using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Tests;

public class CommercialAgreementTests
{
    private static readonly DateOnly Start = new(2027, 1, 1);
    private static readonly DateOnly End = new(2027, 12, 31);
    private static readonly Actor By = new("u-operador", "Operador Teste");

    [Fact]
    public void Cria_acordo_comercial_valido()
    {
        var agreement = CommercialAgreement.Create("UC-001", Start, End, 1.5m, 250m, By);

        Assert.NotEqual(Guid.Empty, agreement.Id);
        Assert.Equal("UC-001", agreement.ConsumerUnitCode);
        Assert.Equal(Start, agreement.StartDate);
        Assert.Equal(End, agreement.EndDate);
        Assert.Equal(1.5m, agreement.ContractedAverageMw);
        Assert.Equal(250m, agreement.PricePerMwh);
    }

    [Fact]
    public void Aceita_acordo_de_um_unico_dia()
    {
        var agreement = CommercialAgreement.Create("UC-001", Start, Start, 1m, 100m, By);

        Assert.Equal(agreement.StartDate, agreement.EndDate);
    }

    [Fact]
    public void Remove_espacos_do_codigo_da_unidade()
    {
        var agreement = CommercialAgreement.Create("  UC-001  ", Start, End, 1m, 100m, By);

        Assert.Equal("UC-001", agreement.ConsumerUnitCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejeita_unidade_consumidora_vazia(string? codigo)
    {
        Assert.Throws<DomainException>(() => CommercialAgreement.Create(codigo!, Start, End, 1m, 100m, By));
    }

    [Fact]
    public void Rejeita_fim_anterior_ao_inicio()
    {
        var ex = Assert.Throws<DomainException>(() =>
            CommercialAgreement.Create("UC-001", End, Start, 1m, 100m, By));

        Assert.Equal("O fim do acordo comercial não pode ser anterior ao início.", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejeita_volume_zero_ou_negativo(int volume)
    {
        var ex = Assert.Throws<DomainException>(() =>
            CommercialAgreement.Create("UC-001", Start, End, volume, 100m, By));

        Assert.Equal("O volume contratado deve ser maior que zero.", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejeita_preco_zero_ou_negativo(int preco)
    {
        var ex = Assert.Throws<DomainException>(() =>
            CommercialAgreement.Create("UC-001", Start, End, 1m, preco, By));

        Assert.Equal("O preço por MWh deve ser maior que zero.", ex.Message);
    }
}
