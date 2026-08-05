using ActionOrange.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class PlanejamentoProjetoConfiguration : IEntityTypeConfiguration<PlanejamentoProjeto>
{
    public void Configure(EntityTypeBuilder<PlanejamentoProjeto> builder)
    {
        builder.ToTable("planejamentos_projeto");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();
        builder.Property(x => x.ProjetoId).IsRequired();
        builder.Property(x => x.ParceiroId).IsRequired();
        builder.Property(x => x.CustoHoraParceiro).HasColumnType("numeric(16,2)");
        builder.Property(x => x.QuantidadeHorasParceiro).IsRequired();
        builder.Property(x => x.CustoParceiroProjeto).HasColumnType("numeric(16,2)");
        builder.Property(x => x.Ativo).IsRequired();

        // Um Parceiro só pode ter um vínculo (ativo ou não) por Projeto — evita alocações duplicadas/conflitantes.
        builder.HasIndex(x => new { x.ProjetoId, x.ParceiroId }).IsUnique();
        builder.HasIndex(x => x.OrganizacaoId);
    }
}
