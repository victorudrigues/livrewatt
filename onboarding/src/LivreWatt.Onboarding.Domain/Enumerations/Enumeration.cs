namespace LivreWatt.Onboarding.Domain.Enumerations;


public abstract class Enumeration : IEquatable<Enumeration>
{
    protected Enumeration(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public int Id { get; }
    public string Name { get; }

    public bool Equals(Enumeration? other)
        => other is not null && GetType() == other.GetType() && Id == other.Id;

    public override bool Equals(object? obj) => Equals(obj as Enumeration);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public override string ToString() => Name;
}
