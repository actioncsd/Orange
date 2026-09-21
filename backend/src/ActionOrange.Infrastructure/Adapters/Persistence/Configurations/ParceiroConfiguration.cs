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
        builder.Property(x => x.UsuarioId);
        builder.Property(x => x.Nome).HasMaxLength(40).IsRequired();

        builder.Property(x => x.Cpf)
            .HasConversion(cpf => cpf!.Value, value => Cpf.Create(value))
            .HasColumnName("cpf")
            .HasMaxLength(14);

        builder.Property(x => x.Perfil).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.TipoContrato).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Funcao).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.CustoHora).HasColumnType("numeric(16,2)");
        builder.Property(x => x.Ativo).IsRequired();
        builder.Property(x => x.DataEntrada).IsRequired();

        // A mesma pessoa pode ser membro de várias organizações, mas só uma vez em cada uma.
        builder.HasIndex(x => new { x.OrganizacaoId, x.Cpf }).IsUnique().HasFilter("cpf IS NOT NULL");
        builder.HasIndex(x => new { x.OrganizacaoId, x.UsuarioId }).IsUnique().HasFilter("\"UsuarioId\" IS NOT NULL");
        builder.HasIndex(x => x.UsuarioId);
        builder.HasIndex(x => x.OrganizacaoId);
    }
}
