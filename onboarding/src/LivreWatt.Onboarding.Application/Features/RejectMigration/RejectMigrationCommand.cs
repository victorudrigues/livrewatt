namespace LivreWatt.Onboarding.Application.Features.RejectMigration;

public sealed record RejectMigrationCommand(Guid MigrationId, string Reason);
