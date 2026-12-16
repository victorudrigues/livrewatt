namespace LivreWatt.Onboarding.Application.Abstractions;

// Contrato de um caso de uso que muda o estado do sistema: recebe um comando e devolve um resultado.
//
// É a nossa abstração, sem biblioteca de mediator. O endpoint conhece só esta interface, e a
// ligação com o handler concreto é feita no registro de dependências, visível e verificada na
// compilação. Se mais tarde surgir algo que valha para todos os comandos (log, métricas,
// autorização), um decorador sobre esta interface resolve num lugar só.
public interface ICommandHandler<in TCommand, TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken ct = default);
}

// Variante para comandos que não devolvem nada, como as transições de estado do pedido:
// o sucesso é não lançar exceção, e o endpoint responde 204.
public interface ICommandHandler<in TCommand>
{
    Task Handle(TCommand command, CancellationToken ct = default);
}
