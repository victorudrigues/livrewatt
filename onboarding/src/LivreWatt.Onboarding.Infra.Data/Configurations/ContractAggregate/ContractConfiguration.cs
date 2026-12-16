using LivreWatt.Onboarding.Domain.Aggregates.ContractAggregate;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LivreWatt.Onboarding.Infra.Data.Configurations.ContractAggregate;

public sealed class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.ToTable("Contracts");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ConsumerUnitCode).HasMaxLength(40).IsRequired();

        // Sem precisão explícita o EF avisa e o SQL Server arredonda sem aviso.
        // O volume tem 6 casas decimais, a mesma precisão com que a CCEE registra o MW médio.
        builder.Property(x => x.ContractedAverageMw).HasPrecision(18, 6);
        builder.Property(x => x.PricePerMwh).HasPrecision(18, 2);

        // Não é único: o mesmo código pode ter vários contratos em períodos diferentes.
        // Serve à consulta de sobreposição, que filtra por unidade e por período.
        builder.HasIndex(x => new { x.ConsumerUnitCode, x.StartDate, x.EndDate });
    }
}
