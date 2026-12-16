using LivreWatt.Onboarding.Domain.Aggregates.ContractAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Tests;

public class ContractTests
{
    private static readonly DateOnly Start = new(2027, 1, 1);
    private static readonly DateOnly End = new(2027, 12, 31);

    [Fact]
    public void Cria_contrato_valido()
    {
        var contract = Contract.Create("UC-001", Start, End, 1.5m, 250m);

        Assert.NotEqual(Guid.Empty, contract.Id);
        Assert.Equal("UC-001", contract.ConsumerUnitCode);
        Assert.Equal(Start, contract.StartDate);
        Assert.Equal(End, contract.EndDate);
        Assert.Equal(1.5m, contract.ContractedAverageMw);
        Assert.Equal(250m, contract.PricePerMwh);
    }

    [Fact]
    public void Aceita_contrato_de_um_unico_dia()
    {
        var contract = Contract.Create("UC-001", Start, Start, 1m, 100m);

        Assert.Equal(contract.StartDate, contract.EndDate);
    }

    [Fact]
    public void Remove_espacos_do_codigo_da_unidade()
    {
        var contract = Contract.Create("  UC-001  ", Start, End, 1m, 100m);

        Assert.Equal("UC-001", contract.ConsumerUnitCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejeita_unidade_consumidora_vazia(string? codigo)
    {
        Assert.Throws<DomainException>(() => Contract.Create(codigo!, Start, End, 1m, 100m));
    }

    [Fact]
    public void Rejeita_fim_anterior_ao_inicio()
    {
        var ex = Assert.Throws<DomainException>(() =>
            Contract.Create("UC-001", End, Start, 1m, 100m));

        Assert.Equal("O fim do contrato não pode ser anterior ao início.", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejeita_volume_zero_ou_negativo(int volume)
    {
        var ex = Assert.Throws<DomainException>(() =>
            Contract.Create("UC-001", Start, End, volume, 100m));

        Assert.Equal("O volume contratado deve ser maior que zero.", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejeita_preco_zero_ou_negativo(int preco)
    {
        var ex = Assert.Throws<DomainException>(() =>
            Contract.Create("UC-001", Start, End, 1m, preco));

        Assert.Equal("O preço por MWh deve ser maior que zero.", ex.Message);
    }
}
