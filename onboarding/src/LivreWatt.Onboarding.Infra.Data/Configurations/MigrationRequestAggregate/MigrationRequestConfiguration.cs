using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LivreWatt.Onboarding.Infra.Data.Configurations.MigrationRequestAggregate;

public sealed class MigrationRequestConfiguration : IEntityTypeConfiguration<MigrationRequest>
{
    public void Configure(EntityTypeBuilder<MigrationRequest> builder)
    {
        builder.ToTable("MigrationRequests");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ConsumerUnitCode).HasMaxLength(40).IsRequired();
        builder.HasIndex(x => x.ConsumerUnitCode).IsUnique();
    }
}
