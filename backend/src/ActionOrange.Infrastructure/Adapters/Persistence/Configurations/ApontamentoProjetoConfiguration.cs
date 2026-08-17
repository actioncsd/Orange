using ActionOrange.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class ApontamentoProjetoConfiguration : IEntityTypeConfiguration<ApontamentoProjeto>
{
    public void Configure(EntityTypeBuilder<ApontamentoProjeto> builder)
    {
        builder.ToTable("apontamentos_projeto");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();
        builder.Property(x => x.ParceiroId).IsRequired();
        builder.Property(x => x.DataApontamento).IsRequired();
        builder.Property(x => x.ProjetoId).IsRequired();
        builder.Property(x => x.DescricaoAtividade).HasMaxLength(50).IsRequired();
        builder.Property(x => x.HorasAlocadas).HasColumnType("numeric(3,1)");

        builder.HasIndex(x => new { x.ParceiroId, x.DataApontamento });
        builder.HasIndex(x => x.ProjetoId);
        builder.HasIndex(x => x.OrganizacaoId);
    }
}
