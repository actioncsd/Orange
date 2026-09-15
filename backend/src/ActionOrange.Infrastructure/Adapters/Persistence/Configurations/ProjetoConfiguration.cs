using ActionOrange.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class ProjetoConfiguration : IEntityTypeConfiguration<Projeto>
{
    public void Configure(EntityTypeBuilder<Projeto> builder)
    {
        builder.ToTable("projetos");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();
        builder.Property(x => x.ContaId).IsRequired();
        builder.Property(x => x.CodigoProjeto).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Nome).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Descricao).HasMaxLength(100);
        builder.Property(x => x.GerenteResponsavelId).IsRequired();
        builder.Property(x => x.TipoProjeto).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.CustoComercialPlanejado).HasColumnType("numeric(16,2)");
        builder.Property(x => x.ValorVenda).HasColumnType("numeric(16,2)");
        builder.Property(x => x.Impostos).HasColumnType("numeric(16,2)");
        builder.Property(x => x.MargemPlanejada).HasColumnType("numeric(16,2)");
        builder.Property(x => x.Ativo).IsRequired();

        // O código identifica o projeto dentro da organização; outra organização pode usar o mesmo código.
        builder.HasIndex(x => new { x.OrganizacaoId, x.CodigoProjeto }).IsUnique();
        builder.HasIndex(x => x.ContaId);
        builder.HasIndex(x => x.OrganizacaoId);
    }
}
