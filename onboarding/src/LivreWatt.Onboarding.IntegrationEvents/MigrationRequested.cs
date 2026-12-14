namespace LivreWatt.Onboarding.IntegrationEvents;

// Contrato público do evento: o que outros serviços recebem quando um pedido é criado.
public sealed record MigrationRequested(Guid MigrationId, string ConsumerUnitCode, DateOnly MigrationDate);
