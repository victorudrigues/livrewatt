using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LivreWatt.Onboarding.Infra.Data.Configurations.MigrationRequestAggregate;

public sealed class MigrationStatusChangeConfiguration : IEntityTypeConfiguration<MigrationStatusChange>
{
    public void Configure(EntityTypeBuilder<MigrationStatusChange> builder)
    {
        builder.ToTable("MigrationStatusHistory");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.PreviousStatus).HasConversion(status => status!.Id, id => MigrationStatus.FromId(id));
        builder.Property(x => x.NewStatus).HasConversion(status => status.Id, id => MigrationStatus.FromId(id)).IsRequired();
        builder.Property(x => x.OccurredAt).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(MigrationStatusChange.ReasonMaxLength);
        builder.Property(x => x.ChangedById).HasMaxLength(Actor.IdMaxLength).IsRequired();
        builder.Property(x => x.ChangedByName).HasMaxLength(Actor.NameMaxLength).IsRequired();
        builder.Ignore(x => x.ChangedBy);

        builder.HasIndex(x => x.MigrationRequestId);
    }
}
