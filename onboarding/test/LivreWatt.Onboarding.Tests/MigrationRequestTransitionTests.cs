using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Tests;

public class MigrationRequestTransitionTests
{
    // Datas fixas: o teste dá o mesmo resultado em qualquer dia em que rodar.
    private static readonly DateOnly Today = new(2026, 12, 10);
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly Actor By = new("u-operador", "Operador Teste");

    private static MigrationRequest NewRequest()
        => MigrationRequest.Create("UC-001", Today.AddDays(90), Today, Now, By);

    // MigrationStatus é uma classe, então não cabe em [InlineData] (só aceita constantes).
    // Os dados usam o texto do estado, que também deixa o relatório de testes legível.
    private static MigrationStatus Status(string name)
        => MigrationStatus.List().Single(x => x.Name == name);

    // Leva um pedido novo até o estado desejado, sempre pelo caminho permitido.
    private static MigrationRequest InState(MigrationStatus status)
    {
        var request = NewRequest();

        if (status == MigrationStatus.Rejected)
        {
            request.Reject("Documentação incompleta.", Now, By);
            return request;
        }

        if (status == MigrationStatus.Cancelled)
        {
            request.Cancel("Cliente desistiu.", Now, By);
            return request;
        }

        if (status == MigrationStatus.Requested) return request;

        request.ValidateByDistributor(Now, By);
        if (status == MigrationStatus.DistributorValidated) return request;

        request.RegisterSignedContract(Now, By);
        if (status == MigrationStatus.ContractSigned) return request;

        request.Activate(Now, By);
        return request;
    }

    private static void Apply(MigrationRequest request, string action)
    {
        switch (action)
        {
            case "validate": request.ValidateByDistributor(Now, By); break;
            case "sign": request.RegisterSignedContract(Now, By); break;
            case "activate": request.Activate(Now, By); break;
            case "reject": request.Reject("Motivo informado.", Now, By); break;
            case "cancel": request.Cancel("Motivo informado.", Now, By); break;
            default: throw new ArgumentException($"Ação desconhecida: {action}");
        }
    }

    [Fact]
    public void Pedido_nasce_solicitado_com_um_registro_no_historico()
    {
        var request = NewRequest();

        Assert.Equal(MigrationStatus.Requested, request.Status);

        var first = Assert.Single(request.History);
        Assert.Null(first.PreviousStatus);
        Assert.Equal(MigrationStatus.Requested, first.NewStatus);
        Assert.Equal(Now, first.OccurredAt);
        Assert.Equal(request.Id, first.MigrationRequestId);
    }

    [Fact]
    public void Caminho_completo_chega_a_ativo_e_registra_cada_passo()
    {
        var request = NewRequest();

        request.ValidateByDistributor(Now.AddDays(1), By);
        request.RegisterSignedContract(Now.AddDays(2), By);
        request.Activate(Now.AddDays(3), By);

        Assert.Equal(MigrationStatus.Active, request.Status);

        var steps = request.History.Select(h => (h.PreviousStatus, h.NewStatus)).ToArray();
        Assert.Equal(
            new (MigrationStatus?, MigrationStatus)[]
            {
                (null, MigrationStatus.Requested),
                (MigrationStatus.Requested, MigrationStatus.DistributorValidated),
                (MigrationStatus.DistributorValidated, MigrationStatus.ContractSigned),
                (MigrationStatus.ContractSigned, MigrationStatus.Active)
            },
            steps);

        Assert.Equal(Now.AddDays(3), request.History.Last().OccurredAt);
    }

    [Theory]
    [InlineData("Solicitado", "validate", "Validado pela distribuidora")]
    [InlineData("Solicitado", "reject", "Rejeitado")]
    [InlineData("Solicitado", "cancel", "Cancelado")]
    [InlineData("Validado pela distribuidora", "sign", "CCV assinado")]
    [InlineData("Validado pela distribuidora", "reject", "Rejeitado")]
    [InlineData("Validado pela distribuidora", "cancel", "Cancelado")]
    [InlineData("CCV assinado", "activate", "Ativo")]
    [InlineData("CCV assinado", "cancel", "Cancelado")]
    public void Aceita_as_transicoes_permitidas(string startName, string action, string expectedName)
    {
        var start = Status(startName);
        var expected = Status(expectedName);
        var request = InState(start);

        Apply(request, action);

        Assert.Equal(expected, request.Status);
        var last = request.History.Last();
        Assert.Equal(start, last.PreviousStatus);
        Assert.Equal(expected, last.NewStatus);
    }

    [Theory]
    [InlineData("Solicitado", "sign")]
    [InlineData("Solicitado", "activate")]
    [InlineData("Validado pela distribuidora", "validate")]
    [InlineData("Validado pela distribuidora", "activate")]
    [InlineData("CCV assinado", "validate")]
    [InlineData("CCV assinado", "sign")]
    [InlineData("CCV assinado", "reject")]
    [InlineData("Ativo", "validate")]
    [InlineData("Ativo", "sign")]
    [InlineData("Ativo", "activate")]
    [InlineData("Ativo", "reject")]
    [InlineData("Ativo", "cancel")]
    [InlineData("Rejeitado", "validate")]
    [InlineData("Rejeitado", "sign")]
    [InlineData("Rejeitado", "activate")]
    [InlineData("Rejeitado", "reject")]
    [InlineData("Rejeitado", "cancel")]
    [InlineData("Cancelado", "validate")]
    [InlineData("Cancelado", "sign")]
    [InlineData("Cancelado", "activate")]
    [InlineData("Cancelado", "reject")]
    [InlineData("Cancelado", "cancel")]
    public void Recusa_as_transicoes_que_nao_existem_e_nao_altera_nada(string startName, string action)
    {
        var start = Status(startName);
        var request = InState(start);
        var historyBefore = request.History.Count;

        Assert.Throws<DomainException>(() => Apply(request, action));

        Assert.Equal(start, request.Status);
        Assert.Equal(historyBefore, request.History.Count);
    }

    [Fact]
    public void Mensagem_de_transicao_invalida_nomeia_os_dois_estados()
    {
        var request = InState(MigrationStatus.Active);

        var ex = Assert.Throws<DomainException>(() => request.Cancel("Motivo.", Now, By));

        Assert.Equal("Não é possível mudar o pedido de Ativo para Cancelado.", ex.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejeitar_exige_motivo(string? reason)
    {
        var request = NewRequest();

        var ex = Assert.Throws<DomainException>(() => request.Reject(reason!, Now, By));

        Assert.Equal("Informe o motivo da rejeição.", ex.Message);
        Assert.Equal(MigrationStatus.Requested, request.Status);
        Assert.Single(request.History);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cancelar_exige_motivo(string? reason)
    {
        var request = NewRequest();

        var ex = Assert.Throws<DomainException>(() => request.Cancel(reason!, Now, By));

        Assert.Equal("Informe o motivo do cancelamento.", ex.Message);
        Assert.Equal(MigrationStatus.Requested, request.Status);
        Assert.Single(request.History);
    }

    [Fact]
    public void Motivo_e_gravado_sem_espacos_nas_pontas()
    {
        var request = NewRequest();

        request.Reject("  Fora do prazo da distribuidora.  ", Now, By);

        Assert.Equal("Fora do prazo da distribuidora.", request.History.Last().Reason);
    }

    [Fact]
    public void Transicoes_sem_motivo_nao_gravam_motivo()
    {
        var request = NewRequest();

        request.ValidateByDistributor(Now, By);

        Assert.Null(request.History.Last().Reason);
    }
}
