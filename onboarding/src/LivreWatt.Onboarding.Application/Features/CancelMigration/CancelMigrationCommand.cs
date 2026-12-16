namespace LivreWatt.Onboarding.Application.Features.CancelMigration;

public sealed record CancelMigrationCommand(Guid MigrationId, string Reason);
