using LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Infra.Data.Inbox;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data.Context;

// Contexto isolado: só declara as tabelas. O mapeamento de cada entidade fica em
// Configurations, e é aplicado aqui de uma vez, sem listar classe por classe.
public sealed class OnboardingDbContext(DbContextOptions<OnboardingDbContext> options)
    : DbContext(options)
{
    public DbSet<MigrationRequest> MigrationRequests => Set<MigrationRequest>();
    public DbSet<CommercialAgreement> CommercialAgreements => Set<CommercialAgreement>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder model)
        => model.ApplyConfigurationsFromAssembly(typeof(OnboardingDbContext).Assembly);
}
