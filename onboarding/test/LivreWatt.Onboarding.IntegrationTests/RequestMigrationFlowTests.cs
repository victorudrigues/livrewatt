using System.Net;
using System.Net.Http.Json;
using LivreWatt.Onboarding.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rebus.Bus;

namespace LivreWatt.Onboarding.IntegrationTests;

[Collection(OnboardingCollection.Name)]
public sealed class RequestMigrationFlowTests(OnboardingApiFixture api)
{
    private sealed record CreatedBody(Guid Id);

    // Cada teste usa uma unidade nova: o banco é compartilhado e a unidade é única.
    private static string NewUnitCode() => $"UC-{Guid.NewGuid():N}"[..20];

    private static DateOnly DateWithEnoughNotice() => DateOnly.FromDateTime(DateTime.Today).AddDays(120);

    private Task<HttpResponseMessage> PostAsync(string unitCode, DateOnly date)
        => api.Client.PostAsJsonAsync("/migrations", new { consumerUnitCode = unitCode, migrationDate = date });

    [Fact]
    public async Task Pedido_valido_grava_no_banco_e_o_consumidor_processa_o_evento()
    {
        var response = await PostAsync(NewUnitCode(), DateWithEnoughNotice());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<CreatedBody>())!.Id;

        // Gravado na própria requisição, junto com a linha do Outbox.
        var saved = await api.QueryAsync(db => db.MigrationRequests.AnyAsync(x => x.Id == id));
        Assert.True(saved);

        // Chegou ao consumidor: Outbox -> RabbitMQ -> handler -> tabela de mensagens processadas.
        await Wait.UntilAsync(
            () => api.QueryAsync(db => db.ProcessedMessages.AnyAsync(x => x.Id == id)),
            $"o consumidor processar o evento do pedido {id}");
    }

    [Fact]
    public async Task Unidade_repetida_e_recusada_e_nao_cria_segundo_pedido()
    {
        var code = NewUnitCode();
        var date = DateWithEnoughNotice();

        Assert.Equal(HttpStatusCode.Created, (await PostAsync(code, date)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(code, date)).StatusCode);

        var total = await api.QueryAsync(db => db.MigrationRequests.CountAsync(x => x.ConsumerUnitCode == code));
        Assert.Equal(1, total);
    }

    [Fact]
    public async Task Data_com_menos_de_90_dias_e_recusada_e_nao_grava()
    {
        var code = NewUnitCode();
        var tooSoon = DateOnly.FromDateTime(DateTime.Today).AddDays(30);

        var response = await PostAsync(code, tooSoon);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var total = await api.QueryAsync(db => db.MigrationRequests.CountAsync(x => x.ConsumerUnitCode == code));
        Assert.Equal(0, total);
    }

    [Fact]
    public async Task Evento_entregue_duas_vezes_produz_o_efeito_uma_vez()
    {
        var message = new MigrationRequested(Guid.NewGuid(), NewUnitCode(), DateWithEnoughNotice());
        var bus = api.Services.GetRequiredService<IBus>();

        // A fila entrega "pelo menos uma vez": o mesmo evento pode chegar repetido.
        await bus.Publish(message);
        await bus.Publish(message);

        await Wait.UntilAsync(
            () => api.Logs.Contains($"Evento do pedido {message.MigrationId} já foi processado"),
            "o consumidor ignorar a segunda entrega");

        var total = await api.QueryAsync(db => db.ProcessedMessages.CountAsync(x => x.Id == message.MigrationId));
        Assert.Equal(1, total);
    }
}
