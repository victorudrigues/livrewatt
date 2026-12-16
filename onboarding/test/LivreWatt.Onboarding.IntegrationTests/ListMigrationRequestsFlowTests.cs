using System.Net;
using System.Net.Http.Json;

namespace LivreWatt.Onboarding.IntegrationTests;

// Listagem de pedidos pela API de verdade. O banco é compartilhado com os outros testes,
// então cada teste olha só para os pedidos que ele mesmo criou.
[Collection(OnboardingCollection.Name)]
public sealed class ListMigrationRequestsFlowTests(OnboardingApiFixture api)
{
    private sealed record CreatedBody(Guid Id);
    private sealed record StatusBody(int Id, string Name);
    private sealed record ItemBody(Guid Id, string ConsumerUnitCode, DateOnly MigrationDate, StatusBody Status, DateTimeOffset UpdatedAt);
    private sealed record ProblemBody(string? Detail);

    private static string NewUnitCode() => $"UC-{Guid.NewGuid():N}"[..20];

    private static DateOnly DateWithEnoughNotice() => DateOnly.FromDateTime(DateTime.Today).AddDays(120);

    private async Task<Guid> CreateAsync()
    {
        var response = await api.Client.PostAsJsonAsync(
            "/migrations", new { consumerUnitCode = NewUnitCode(), migrationDate = DateWithEnoughNotice() });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedBody>())!.Id;
    }

    private async Task ValidateAsync(Guid id)
        => Assert.Equal(HttpStatusCode.NoContent,
            (await api.Client.PostAsync($"/migrations/{id}/validate", content: null)).StatusCode);

    private async Task<List<ItemBody>> ListAsync(string query = "")
    {
        var response = await api.Client.GetAsync($"/migrations{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<ItemBody>>())!;
    }

    [Fact]
    public async Task Pedido_novo_aparece_na_lista_Solicitado_e_com_a_data_da_migracao()
    {
        var id = await CreateAsync();

        var item = Assert.Single((await ListAsync()).Where(x => x.Id == id));

        Assert.Equal(1, item.Status.Id);
        Assert.Equal("Solicitado", item.Status.Name);
        Assert.Equal(DateWithEnoughNotice(), item.MigrationDate);
    }

    [Fact]
    public async Task Filtro_por_estado_devolve_so_os_pedidos_naquele_estado()
    {
        var requested = await CreateAsync();
        var validated = await CreateAsync();
        await ValidateAsync(validated);

        var items = await ListAsync("?status=2");

        Assert.Contains(items, x => x.Id == validated);
        Assert.DoesNotContain(items, x => x.Id == requested);
        Assert.All(items, x => Assert.Equal(2, x.Status.Id));
    }

    [Fact]
    public async Task Pedido_alterado_por_ultimo_vem_primeiro()
    {
        var older = await CreateAsync();
        var newer = await CreateAsync();

        var before = (await ListAsync()).Select(x => x.Id).ToList();
        Assert.True(before.IndexOf(newer) < before.IndexOf(older));

        await ValidateAsync(older);

        var after = (await ListAsync()).Select(x => x.Id).ToList();
        Assert.True(after.IndexOf(older) < after.IndexOf(newer));
    }

    [Fact]
    public async Task Estado_que_nao_existe_no_filtro_responde_400_com_o_motivo()
    {
        var response = await api.Client.GetAsync("/migrations?status=99");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemBody>();
        Assert.Contains("inválido", problem!.Detail);
    }
}
