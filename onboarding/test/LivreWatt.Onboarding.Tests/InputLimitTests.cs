using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.ConsumerUnits;
using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Tests;

// Os limites batem com as colunas do banco: passar deles tem que ser recusado no domínio,
// com mensagem, antes de virar erro de truncamento no SaveChanges.
public class InputLimitTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly Actor By = new("u-gestor", "Gestor Teste");

    [Fact]
    public void Codigo_da_unidade_no_limite_e_aceito()
    {
        var code = new string('U', ConsumerUnitCodeRule.MaxLength);

        var request = MigrationRequest.Create($"  {code}  ", Today.AddDays(120), Today, Now, By);

        Assert.Equal(code, request.ConsumerUnitCode);
    }

    [Fact]
    public void Codigo_da_unidade_acima_do_limite_e_recusado_no_pedido()
    {
        var ex = Assert.Throws<DomainException>(() =>
            MigrationRequest.Create(new string('U', ConsumerUnitCodeRule.MaxLength + 1), Today.AddDays(120), Today, Now, By));

        Assert.Equal("O código da unidade consumidora tem no máximo 40 caracteres.", ex.Message);
    }

    [Fact]
    public void Codigo_da_unidade_acima_do_limite_e_recusado_no_acordo()
    {
        Assert.Throws<DomainException>(() => CommercialAgreement.Create(
            new string('U', ConsumerUnitCodeRule.MaxLength + 1), Today, Today.AddMonths(12), 1m, 100m, By));
    }

    [Fact]
    public void Motivo_no_limite_e_aceito()
    {
        var request = MigrationRequest.Create("UC-001", Today.AddDays(120), Today, Now, By);

        request.Cancel(new string('m', MigrationStatusChange.ReasonMaxLength), Now, By);

        Assert.Equal(MigrationStatus.Cancelled, request.Status);
    }

    [Fact]
    public void Motivo_acima_do_limite_e_recusado_sem_mudar_o_pedido()
    {
        var request = MigrationRequest.Create("UC-001", Today.AddDays(120), Today, Now, By);

        var ex = Assert.Throws<DomainException>(() =>
            request.Reject(new string('m', MigrationStatusChange.ReasonMaxLength + 1), Now, By));

        Assert.Equal("O motivo tem no máximo 500 caracteres.", ex.Message);
        Assert.Equal(MigrationStatus.Requested, request.Status);
        Assert.Single(request.History);
    }
}
