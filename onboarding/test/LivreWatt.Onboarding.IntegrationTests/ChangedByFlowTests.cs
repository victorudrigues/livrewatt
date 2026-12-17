using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LivreWatt.BuildingBlocks.Security;
using LivreWatt.Onboarding.Domain.Actors;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.IntegrationTests;

// O autor vem do token validado, não do corpo da requisição: o cliente não tem como dizer
// "fui eu" por outra pessoa.
[Collection(OnboardingCollection.Name)]
public sealed class ChangedByFlowTests(OnboardingApiFixture api)
{
    private static string NewUnit() => $"UC-AUT-{Guid.NewGuid():N}"[..20];

    [Fact]
    public async Task Historico_mostra_o_usuario_do_token_em_cada_mudanca()
    {
        using var operador = api.CreateClient(api.Tokens.For(LivreWattRoles.Operador));
        using var gestor = api.CreateClient(api.Tokens.For(LivreWattRoles.Gestor));

        var created = await operador.PostAsJsonAsync("/migrations", new
        {
            consumerUnitCode = NewUnit(),
            migrationDate = DateOnly.FromDateTime(DateTime.Today.AddDays(120))
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NoContent, (await operador.PostAsync($"/migrations/{id}/validate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await gestor.PostAsJsonAsync($"/migrations/{id}/cancel", new { reason = "Cliente desistiu." })).StatusCode);

        var details = await operador.GetFromJsonAsync<JsonElement>($"/migrations/{id}");
        var authors = details.GetProperty("history").EnumerateArray()
            .Select(h => h.GetProperty("changedBy").GetProperty("name").GetString())
            .ToList();

        Assert.Equal([LivreWattRoles.Operador, LivreWattRoles.Operador, LivreWattRoles.Gestor], authors);
    }

    [Fact]
    public async Task Autor_gravado_e_o_sub_do_token_e_nao_um_valor_generico()
    {
        using var operador = api.CreateClient(api.Tokens.For(LivreWattRoles.Operador));

        var created = await operador.PostAsJsonAsync("/migrations", new
        {
            consumerUnitCode = NewUnit(),
            migrationDate = DateOnly.FromDateTime(DateTime.Today.AddDays(120))
        });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var change = await api.QueryAsync(db => db.Set<Domain.Aggregates.MigrationRequestAggregate.MigrationStatusChange>()
            .AsNoTracking()
            .SingleAsync(c => c.MigrationRequestId == id));

        Assert.True(Guid.TryParse(change.ChangedById, out _), $"sub esperado, veio '{change.ChangedById}'");
        Assert.NotEqual(Actor.Legacy.Id, change.ChangedById);
    }
}
