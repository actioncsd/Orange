using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class ContaConfiguration : IEntityTypeConfiguration<Conta>
{
    public void Configure(EntityTypeBuilder<Conta> builder)
    {
        builder.ToTable("contas");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();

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

        builder.Property(x => x.Ativo).IsRequired();

        // Organizações diferentes podem atender o mesmo cliente: o CNPJ só é único dentro de cada organização.
        builder.HasIndex(x => new { x.OrganizacaoId, x.Cnpj }).IsUnique();
        builder.HasIndex(x => x.OrganizacaoId);
    }
}
