using LivreWatt.Onboarding.Domain.Actors;
using System.Net;
using System.Net.Http.Json;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;
using LivreWatt.Onboarding.Domain.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LivreWatt.Onboarding.IntegrationTests;

// Ciclo de vida do pedido pela API de verdade, com banco e broker em containers.
// Os números dos estados fazem parte do contrato: 1 Solicitado, 2 Validado pela distribuidora,
// 3 CCV assinado, 4 Ativo, 5 Rejeitado, 6 Cancelado.
[Collection(OnboardingCollection.Name)]
public sealed class MigrationLifecycleFlowTests(OnboardingApiFixture api)
{
    private sealed record CreatedBody(Guid Id);
    private sealed record StatusBody(int Id, string Name);
    private sealed record ChangeBody(StatusBody? PreviousStatus, StatusBody NewStatus, DateTimeOffset OccurredAt, string? Reason);
    private sealed record DetailsBody(Guid Id, string ConsumerUnitCode, StatusBody Status, List<ChangeBody> History);
    private sealed record ProblemBody(string? Title, string? Detail, int? Status);

    // Cada teste usa uma unidade nova: o banco é compartilhado e a unidade é única entre os pedidos em aberto.
    private static string NewUnitCode() => $"UC-{Guid.NewGuid():N}"[..20];

    private static DateOnly DateWithEnoughNotice() => DateOnly.FromDateTime(DateTime.Today).AddDays(120);

    private Task<HttpResponseMessage> RequestAsync(string unitCode)
        => api.Client.PostAsJsonAsync("/migrations", new { consumerUnitCode = unitCode, migrationDate = DateWithEnoughNotice() });

    private async Task<Guid> CreateAsync(string? unitCode = null)
    {
        var response = await RequestAsync(unitCode ?? NewUnitCode());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedBody>())!.Id;
    }

    // As ações sem corpo (validate, sign-contract, activate) ignoram o motivo que enviamos.
    private Task<HttpResponseMessage> ChangeAsync(Guid id, string action, string? reason = null)
        => api.Client.PostAsJsonAsync($"/migrations/{id}/{action}", new { reason });

    private async Task<DetailsBody> GetAsync(Guid id)
    {
        var response = await api.Client.GetAsync($"/migrations/{id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DetailsBody>())!;
    }

    [Fact]
    public async Task Pedido_novo_comeca_Solicitado_com_uma_linha_de_historico()
    {
        var id = await CreateAsync();

        var details = await GetAsync(id);

        Assert.Equal(1, details.Status.Id);
        Assert.Equal("Solicitado", details.Status.Name);
        var first = Assert.Single(details.History);
        Assert.Null(first.PreviousStatus);
        Assert.Equal(1, first.NewStatus.Id);
    }

    [Fact]
    public async Task Caminho_completo_ate_Ativo_registra_cada_passo_no_historico()
    {
        var id = await CreateAsync();

        foreach (var action in new[] { "validate", "sign-contract", "activate" })
            Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(id, action)).StatusCode);

        var details = await GetAsync(id);

        Assert.Equal(4, details.Status.Id);
        Assert.Equal("Ativo", details.Status.Name);
        Assert.Equal(new[] { 1, 2, 3, 4 }, details.History.Select(h => h.NewStatus.Id).ToArray());
        Assert.Equal(new int?[] { null, 1, 2, 3 }, details.History.Select(h => h.PreviousStatus?.Id).ToArray());
    }

    [Theory]
    [InlineData("sign-contract")]
    [InlineData("activate")]
    public async Task Salto_de_estado_e_recusado_e_nao_muda_nada(string action)
    {
        var id = await CreateAsync();

        var response = await ChangeAsync(id, action);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemBody>())!;
        Assert.StartsWith("Não é possível mudar o pedido de Solicitado para", problem.Detail);

        var details = await GetAsync(id);
        Assert.Equal(1, details.Status.Id);
        Assert.Single(details.History);
    }

    [Fact]
    public async Task Rejeitar_sem_motivo_e_recusado_e_nao_muda_nada()
    {
        var id = await CreateAsync();

        var response = await ChangeAsync(id, "reject", reason: "   ");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemBody>())!;
        Assert.Equal("Informe o motivo da rejeição.", problem.Detail);
        Assert.Equal(1, (await GetAsync(id)).Status.Id);
    }

    [Fact]
    public async Task Rejeitar_com_motivo_grava_o_motivo_sem_espacos_nas_pontas()
    {
        var id = await CreateAsync();

        Assert.Equal(HttpStatusCode.NoContent,
            (await ChangeAsync(id, "reject", "  Documentação incompleta  ")).StatusCode);

        var details = await GetAsync(id);
        Assert.Equal(5, details.Status.Id);
        var last = details.History[^1];
        Assert.Equal(1, last.PreviousStatus!.Id);
        Assert.Equal(5, last.NewStatus.Id);
        Assert.Equal("Documentação incompleta", last.Reason);
    }

    [Fact]
    public async Task Cancelar_sem_motivo_e_recusado()
    {
        var id = await CreateAsync();

        var response = await ChangeAsync(id, "cancel");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemBody>())!;
        Assert.Equal("Informe o motivo do cancelamento.", problem.Detail);
        Assert.Equal(1, (await GetAsync(id)).Status.Id);
    }

    [Fact]
    public async Task Cancelar_depois_de_validado_leva_ao_estado_Cancelado()
    {
        var id = await CreateAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(id, "validate")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(id, "cancel", "Cliente desistiu")).StatusCode);

        var details = await GetAsync(id);
        Assert.Equal(6, details.Status.Id);
        Assert.Equal(new[] { 1, 2, 6 }, details.History.Select(h => h.NewStatus.Id).ToArray());
    }

    [Fact]
    public async Task Estado_final_nao_aceita_nova_mudanca()
    {
        var id = await CreateAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(id, "cancel", "Cliente desistiu")).StatusCode);

        var response = await ChangeAsync(id, "validate");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var details = await GetAsync(id);
        Assert.Equal(6, details.Status.Id);
        Assert.Equal(2, details.History.Count);
    }

    [Theory]
    [InlineData("validate")]
    [InlineData("sign-contract")]
    [InlineData("activate")]
    [InlineData("reject")]
    [InlineData("cancel")]
    public async Task Pedido_inexistente_responde_404_em_toda_transicao(string action)
    {
        var response = await ChangeAsync(Guid.NewGuid(), action, reason: "qualquer motivo");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Consultar_pedido_inexistente_responde_404()
    {
        var response = await api.Client.GetAsync($"/migrations/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("reject")]
    [InlineData("cancel")]
    public async Task Pedido_rejeitado_ou_cancelado_libera_a_unidade_para_um_novo_pedido(string action)
    {
        var code = NewUnitCode();
        var first = await CreateAsync(code);

        // Enquanto o primeiro pedido vale, a unidade está ocupada.
        Assert.Equal(HttpStatusCode.BadRequest, (await RequestAsync(code)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(first, action, "Motivo do teste")).StatusCode);

        // Liberada: aceita um novo pedido, e o segundo volta a ocupar a unidade.
        var second = await CreateAsync(code);
        Assert.NotEqual(first, second);
        Assert.Equal(HttpStatusCode.BadRequest, (await RequestAsync(code)).StatusCode);

        var total = await api.QueryAsync(db => db.MigrationRequests.CountAsync(x => x.ConsumerUnitCode == code));
        Assert.Equal(2, total);
    }

    [Fact]
    public async Task Gravar_um_pedido_desatualizado_e_recusado_com_conflito_de_concorrencia()
    {
        var id = await CreateAsync();

        // Duas operações leem o mesmo pedido, ainda Solicitado. Esta guarda a cópia na memória...
        await using var scope = api.Services.CreateAsyncScope();
        var requests = scope.ServiceProvider.GetRequiredService<IMigrationRequestRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var stale = await requests.GetByIdAsync(id);
        Assert.NotNull(stale);

        // ...enquanto a outra chega primeiro e valida o pedido pela API.
        Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(id, "validate")).StatusCode);

        // A cópia antiga ainda acha que está Solicitado e tenta cancelar (permitido para esse estado).
        // O banco percebe que a linha mudou desde a leitura (rowversion) e recusa a gravação.
        stale!.Cancel("Cliente desistiu", DateTimeOffset.UtcNow, new Actor("u-concorrente", "Outro operador"));
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => unitOfWork.SaveChangesAsync());

        // Quem chegou primeiro vence: o pedido segue Validado e o cancelamento não foi gravado.
        var details = await GetAsync(id);
        Assert.Equal(2, details.Status.Id);
        Assert.Equal(new[] { 1, 2 }, details.History.Select(h => h.NewStatus.Id).ToArray());
    }
}
