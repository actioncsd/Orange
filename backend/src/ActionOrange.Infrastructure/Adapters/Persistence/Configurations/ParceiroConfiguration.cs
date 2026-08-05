using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class ParceiroConfiguration : IEntityTypeConfiguration<Parceiro>
{
    public void Configure(EntityTypeBuilder<Parceiro> builder)
    {
        builder.ToTable("parceiros");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();
        builder.Property(x => x.Nome).HasMaxLength(40).IsRequired();

        builder.Property(x => x.Cpf)
            .HasConversion(cpf => cpf.Value, value => Cpf.Create(value))
            .HasColumnName("cpf")
            .HasMaxLength(14)
            .IsRequired();

        builder.Property(x => x.TipoContrato).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Funcao).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.CustoHora).HasColumnType("numeric(16,2)");
        builder.Property(x => x.Ativo).IsRequired();

        builder.HasIndex(x => x.Cpf).IsUnique();
        builder.HasIndex(x => x.OrganizacaoId);
    }
}
