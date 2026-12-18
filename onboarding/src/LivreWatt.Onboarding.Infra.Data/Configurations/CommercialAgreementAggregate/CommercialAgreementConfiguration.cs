using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;
using LivreWatt.Onboarding.Domain.ConsumerUnits;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LivreWatt.Onboarding.Infra.Data.Configurations.CommercialAgreementAggregate;

public sealed class CommercialAgreementConfiguration : IEntityTypeConfiguration<CommercialAgreement>
{
    public void Configure(EntityTypeBuilder<CommercialAgreement> builder)
    {
        builder.ToTable("CommercialAgreements");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ConsumerUnitCode).HasMaxLength(ConsumerUnitCodeRule.MaxLength).IsRequired();

        // Sem precisão explícita o EF avisa e o SQL Server arredonda sem aviso.
        // O volume tem 6 casas decimais, a mesma precisão com que a CCEE registra o MW médio.
        builder.Property(x => x.ContractedAverageMw).HasPrecision(CommercialAgreement.AmountPrecision, CommercialAgreement.VolumeScale);
        builder.Property(x => x.PricePerMwh).HasPrecision(CommercialAgreement.AmountPrecision, CommercialAgreement.PriceScale);
        builder.Property(x => x.CreatedById).HasMaxLength(Actor.IdMaxLength).IsRequired();
        builder.Property(x => x.CreatedByName).HasMaxLength(Actor.NameMaxLength).IsRequired();

        // Não é único: o mesmo código pode ter vários acordos comerciais em períodos diferentes.
        // Serve à consulta de sobreposição, que filtra por unidade e por período.
        builder.HasIndex(x => new { x.ConsumerUnitCode, x.StartDate, x.EndDate });
    }
}
