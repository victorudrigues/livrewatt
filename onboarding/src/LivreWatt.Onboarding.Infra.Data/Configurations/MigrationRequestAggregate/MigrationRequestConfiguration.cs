using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.ConsumerUnits;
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
        builder.Property(x => x.ConsumerUnitCode).HasMaxLength(ConsumerUnitCodeRule.MaxLength).IsRequired();

        // O estado é uma classe de enumeração: no banco vai só o Id (int), e ao ler o EF chama
        // FromId para devolver o objeto. Compacto para indexar e comparar, e o texto para exibir
        // vem de Name, nunca do banco. O valor padrão existe só para os pedidos que já estavam
        // gravados antes dos estados.
        builder.Property(x => x.Status)
            .HasConversion(status => status.Id, id => MigrationStatus.FromId(id))
            .IsRequired()
            .HasDefaultValue(MigrationStatus.Requested);

        // Controle de concorrência otimista: se dois pedidos de mudança chegarem ao mesmo
        // tempo, o segundo falha em vez de sobrescrever o primeiro. A propriedade é "sombra":
        // existe no banco, mas não polui o domínio.
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        // Único só entre os pedidos que ainda valem: Rejeitado e Cancelado liberam a unidade.
        builder.HasIndex(x => x.ConsumerUnitCode)
            .IsUnique()
            .HasFilter($"[Status] <> {MigrationStatus.Rejected.Id} AND [Status] <> {MigrationStatus.Cancelled.Id}");

        // O histórico pertence ao agregado: é gravado e apagado junto com o pedido.
        builder.HasMany(x => x.History)
            .WithOne()
            .HasForeignKey(change => change.MigrationRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.History)
            .HasField("_history")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
