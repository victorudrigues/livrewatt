namespace LivreWatt.Onboarding.Domain.Actors;

// Quem executou uma ação de negócio. Id é o identificador estável do provedor de identidade
// (sub); Name é uma foto do nome no momento da ação, para a trilha de auditoria não depender
// de consultar o provedor nem mudar se o nome mudar depois.
public sealed record Actor
{
    public const int IdMaxLength = 100;
    public const int NameMaxLength = 200;

    // Autor das linhas gravadas antes de o autor passar a ser registrado.
    public static readonly Actor Legacy = new("sistema", "sistema");

    public string Id { get; }
    public string Name { get; }

    public Actor(string id, string name)
    {
        // Sem autor é falha de programação (o endpoint exige token), não regra de negócio:
        // por isso ArgumentException, que vira 500, e não DomainException, que vira 400.
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Id = Truncate(id.Trim(), IdMaxLength);
        Name = Truncate(name.Trim(), NameMaxLength);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
