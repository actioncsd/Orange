using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Nome).HasMaxLength(60).IsRequired();

        builder.Property(x => x.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasColumnName("email")
            .HasMaxLength(Email.TamanhoMaximo)
            .IsRequired();

        builder.Property(x => x.Cpf)
            .HasConversion(cpf => cpf!.Value, value => Cpf.Create(value))
            .HasColumnName("cpf")
            .HasMaxLength(14);

        builder.Property(x => x.SenhaHash).HasColumnName("senha_hash").HasMaxLength(200).IsRequired();
        builder.Property(x => x.EhAdminPlataforma).IsRequired();
        builder.Property(x => x.UltimaOrganizacaoId);
        builder.Property(x => x.SecurityStamp).IsRequired();
        builder.Property(x => x.Ativo).IsRequired();

        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => x.Cpf).IsUnique().HasFilter("cpf IS NOT NULL");
    }
}
