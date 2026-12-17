using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;

namespace LivreWatt.Onboarding.Tests;

public sealed class ActorTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly Actor Operador = new("u-operador", "Operador Teste");
    private static readonly Actor Gestor = new("u-gestor", "Gestor Teste");

    [Theory]
    [InlineData("", "Nome")]
    [InlineData("  ", "Nome")]
    [InlineData("u-1", "")]
    [InlineData("u-1", "   ")]
    public void Autor_sem_id_ou_sem_nome_e_recusado(string id, string name)
        => Assert.ThrowsAny<ArgumentException>(() => new Actor(id, name));

    [Fact]
    public void Autor_e_normalizado_e_limitado_ao_tamanho_da_coluna()
    {
        var actor = new Actor("  u-1  ", new string('a', Actor.NameMaxLength + 50));

        Assert.Equal("u-1", actor.Id);
        Assert.Equal(Actor.NameMaxLength, actor.Name.Length);
    }

    [Fact]
    public void Cada_linha_do_historico_guarda_quem_fez_a_mudanca()
    {
        var request = MigrationRequest.Create("UC-001", Today.AddDays(90), Today, Now, Operador);

        request.ValidateByDistributor(Now.AddDays(1), Operador);
        request.Cancel("Cliente desistiu.", Now.AddDays(2), Gestor);

        var authors = request.History.OrderBy(h => h.OccurredAt).Select(h => h.ChangedBy).ToList();
        Assert.Equal([Operador, Operador, Gestor], authors);
    }

    [Fact]
    public void Transicao_recusada_nao_grava_autor_nenhum()
    {
        var request = MigrationRequest.Create("UC-001", Today.AddDays(90), Today, Now, Operador);

        Assert.ThrowsAny<Exception>(() => request.Activate(Now, Gestor));

        Assert.Single(request.History);
    }

    [Fact]
    public void Acordo_comercial_guarda_quem_registrou()
    {
        var agreement = CommercialAgreement.Create(
            "UC-001", new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31), 1m, 100m, Operador);

        Assert.Equal(Operador.Id, agreement.CreatedById);
        Assert.Equal(Operador.Name, agreement.CreatedByName);
    }
}
