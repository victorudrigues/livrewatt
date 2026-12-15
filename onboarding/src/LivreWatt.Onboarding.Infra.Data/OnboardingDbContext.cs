using LivreWatt.Onboarding.Domain.Request;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data;

public sealed class OnboardingDbContext(DbContextOptions<OnboardingDbContext> options)
    : DbContext(options)
{
    public DbSet<MigrationRequest> MigrationRequests => Set<MigrationRequest>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<MigrationRequest>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.ConsumerUnitCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.MigrationDate);
            e.HasIndex(x => x.ConsumerUnitCode).IsUnique();
        });

        model.Entity<ProcessedMessage>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
        });
    }
}
