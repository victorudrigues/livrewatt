namespace LivreWatt.Onboarding.Infra.Data;

public sealed class ProcessedMessage
{
    public Guid Id { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
}
