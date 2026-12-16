using LivreWatt.Onboarding.Domain.Enumerations;

namespace LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;

// Estado do pedido de migração. O Id é o que se grava no banco e nunca pode mudar; o Name é
// o texto exibido a pessoas. As regras de transição moram aqui, junto dos próprios estados.
public sealed class MigrationStatus : Enumeration
{
    public static readonly MigrationStatus Requested = new(1, "Solicitado");
    public static readonly MigrationStatus DistributorValidated = new(2, "Validado pela distribuidora");
    public static readonly MigrationStatus ContractSigned = new(3, "CCV assinado");
    public static readonly MigrationStatus Active = new(4, "Ativo");
    public static readonly MigrationStatus Rejected = new(5, "Rejeitado");
    public static readonly MigrationStatus Cancelled = new(6, "Cancelado");

    // De cada estado, para onde o pedido pode ir. Ativo, Rejeitado e Cancelado são finais.
    // Fica depois das instâncias porque usa os campos acima na inicialização.
    private static readonly Dictionary<MigrationStatus, MigrationStatus[]> Transitions = new()
    {
        [Requested] = [DistributorValidated, Rejected, Cancelled],
        [DistributorValidated] = [ContractSigned, Rejected, Cancelled],
        [ContractSigned] = [Active, Cancelled],
        [Active] = [],
        [Rejected] = [],
        [Cancelled] = []
    };

    private MigrationStatus(int id, string name) : base(id, name)
    {
    }

    public static IReadOnlyCollection<MigrationStatus> List()
        => [Requested, DistributorValidated, ContractSigned, Active, Rejected, Cancelled];

    // Usado pelo EF Core ao ler do banco: transforma o número de volta no estado.
    public static MigrationStatus FromId(int id)
        => List().FirstOrDefault(x => x.Id == id)
           ?? throw new ArgumentException($"Estado de pedido de migração inválido: {id}", nameof(id));

    public bool CanChangeTo(MigrationStatus target) => Transitions[this].Contains(target);

    public bool IsFinal => Transitions[this].Length == 0;

    public bool RequiresReason => this == Rejected || this == Cancelled;
}
