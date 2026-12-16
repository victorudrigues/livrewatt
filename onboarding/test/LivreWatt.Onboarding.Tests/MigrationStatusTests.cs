using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;

namespace LivreWatt.Onboarding.Tests;

public class MigrationStatusTests
{
    // O Id é o que vai para o banco. Trocar um número aqui faria os pedidos já gravados
    // mudarem de estado sem ninguém perceber, por isso o teste trava cada par Id e nome.
    [Theory]
    [InlineData(1, "Solicitado")]
    [InlineData(2, "Validado pela distribuidora")]
    [InlineData(3, "CCV assinado")]
    [InlineData(4, "Ativo")]
    [InlineData(5, "Rejeitado")]
    [InlineData(6, "Cancelado")]
    public void Ids_gravados_no_banco_nao_mudam(int id, string name)
    {
        var status = MigrationStatus.FromId(id);

        Assert.Equal(name, status.Name);
        Assert.Equal(id, status.Id);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public void FromId_recusa_id_desconhecido(int id)
    {
        Assert.Throws<ArgumentException>(() => MigrationStatus.FromId(id));
    }

    [Fact]
    public void Lista_tem_seis_estados_com_ids_distintos()
    {
        var all = MigrationStatus.List();

        Assert.Equal(6, all.Count);
        Assert.Equal(6, all.Select(x => x.Id).Distinct().Count());
    }

    [Fact]
    public void FromId_devolve_sempre_a_mesma_instancia()
    {
        Assert.Same(MigrationStatus.Active, MigrationStatus.FromId(4));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, true)]
    public void Estados_finais_sao_ativo_rejeitado_e_cancelado(int id, bool isFinal)
    {
        Assert.Equal(isFinal, MigrationStatus.FromId(id).IsFinal);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(6, true)]
    public void So_rejeitado_e_cancelado_exigem_motivo(int id, bool requiresReason)
    {
        Assert.Equal(requiresReason, MigrationStatus.FromId(id).RequiresReason);
    }
}
