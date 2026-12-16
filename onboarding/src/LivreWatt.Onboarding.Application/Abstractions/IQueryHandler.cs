namespace LivreWatt.Onboarding.Application.Abstractions;

// Lado da leitura (o "Q" do CQRS): uma consulta devolve dados e nunca muda o estado do sistema.
// Fica separada do ICommandHandler porque leitura e escrita evoluem por motivos diferentes:
// a leitura pode ganhar projeções e cache, a escrita carrega as regras do domínio.
public interface IQueryHandler<in TQuery, TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken ct = default);
}
