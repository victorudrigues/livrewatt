namespace LivreWatt.Onboarding.Application.Features.RequestMigration;

public sealed record RequestMigrationCommand(string ConsumerUnitCode, DateOnly MigrationDate);
