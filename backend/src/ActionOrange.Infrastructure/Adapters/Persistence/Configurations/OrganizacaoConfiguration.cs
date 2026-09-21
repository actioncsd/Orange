using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class OrganizacaoConfiguration : IEntityTypeConfiguration<Organizacao>
{
    public void Configure(EntityTypeBuilder<Organizacao> builder)
    {
        builder.ToTable("organizacoes");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Cnpj)
            .HasConversion(cnpj => cnpj.Value, value => Cnpj.Create(value))
            .HasColumnName("cnpj")
            .HasMaxLength(18)
            .IsRequired();

        builder.Property(x => x.Nome).HasMaxLength(40).IsRequired();
        builder.Property(x => x.RazaoSocial).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Endereco).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Bairro).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Cidade).HasMaxLength(20).IsRequired();

        builder.Property(x => x.Cep)
            .HasConversion(cep => cep.Value, value => Cep.Create(value))
            .HasColumnName("cep")
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.Uf).HasMaxLength(2).IsRequired();

        builder.Property(x => x.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasColumnName("email")
            .HasMaxLength(Email.TamanhoMaximo)
            .IsRequired();

        builder.Property(x => x.Telefone)
            .HasConversion(telefone => telefone.Value, value => Telefone.Create(value))
            .HasColumnName("telefone")
            .HasMaxLength(15)
            .IsRequired();

        builder.Property(x => x.PercentualImposto).HasColumnType("numeric(5,2)");
        builder.Property(x => x.Ativo).IsRequired();

        builder.HasIndex(x => x.Cnpj).IsUnique();
    }
}
