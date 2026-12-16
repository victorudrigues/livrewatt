using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.IntegrationTests;

[Collection(OnboardingCollection.Name)]
public sealed class RegisterCommercialAgreementFlowTests(OnboardingApiFixture api)
{
    private sealed record CreatedBody(Guid Id);

    // Cada teste usa uma unidade nova: o banco é compartilhado entre os testes.
    private static string NewUnitCode() => $"UC-{Guid.NewGuid():N}"[..20];

    private Task<HttpResponseMessage> PostAsync(string unitCode, DateOnly start, DateOnly end)
        => api.Client.PostAsJsonAsync("/commercial-agreements", new
        {
            consumerUnitCode = unitCode,
            startDate = start,
            endDate = end,
            contractedAverageMw = 1.5m,
            pricePerMwh = 250m
        });

    private Task<int> CountAsync(string unitCode)
        => api.QueryAsync(db => db.CommercialAgreements.CountAsync(x => x.ConsumerUnitCode == unitCode));

    [Fact]
    public async Task Acordo_comercial_valido_e_gravado()
    {
        var code = NewUnitCode();

        var response = await PostAsync(code, new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<CreatedBody>())!.Id;

        var saved = await api.QueryAsync(db => db.CommercialAgreements.SingleAsync(x => x.Id == id));
        Assert.Equal(code, saved.ConsumerUnitCode);
        Assert.Equal(1.5m, saved.ContractedAverageMw);
        Assert.Equal(250m, saved.PricePerMwh);
    }

    [Fact]
    public async Task Periodo_que_se_sobrepoe_a_outro_acordo_da_unidade_e_recusado()
    {
        var code = NewUnitCode();
        Assert.Equal(HttpStatusCode.Created,
            (await PostAsync(code, new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31))).StatusCode);

        var overlapping = await PostAsync(code, new DateOnly(2027, 6, 1), new DateOnly(2028, 5, 31));

        Assert.Equal(HttpStatusCode.BadRequest, overlapping.StatusCode);
        Assert.Equal(1, await CountAsync(code));
    }

    [Fact]
    public async Task Acordo_que_comeca_no_dia_em_que_o_outro_termina_tambem_conflita()
    {
        var code = NewUnitCode();
        Assert.Equal(HttpStatusCode.Created,
            (await PostAsync(code, new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31))).StatusCode);

        var sameDay = await PostAsync(code, new DateOnly(2027, 12, 31), new DateOnly(2028, 12, 31));

        Assert.Equal(HttpStatusCode.BadRequest, sameDay.StatusCode);
        Assert.Equal(1, await CountAsync(code));
    }

    [Fact]
    public async Task Acordo_que_comeca_no_dia_seguinte_ao_fim_do_outro_e_aceito()
    {
        var code = NewUnitCode();
        Assert.Equal(HttpStatusCode.Created,
            (await PostAsync(code, new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31))).StatusCode);

        var next = await PostAsync(code, new DateOnly(2028, 1, 1), new DateOnly(2028, 12, 31));

        Assert.Equal(HttpStatusCode.Created, next.StatusCode);
        Assert.Equal(2, await CountAsync(code));
    }

    [Fact]
    public async Task Unidades_diferentes_podem_ter_acordos_no_mesmo_periodo()
    {
        var first = await PostAsync(NewUnitCode(), new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31));
        var second = await PostAsync(NewUnitCode(), new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
    }

    [Fact]
    public async Task Fim_anterior_ao_inicio_e_recusado_e_nao_grava()
    {
        var code = NewUnitCode();

        var response = await PostAsync(code, new DateOnly(2027, 12, 31), new DateOnly(2027, 1, 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await CountAsync(code));
    }
}
