using ActionOrange.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class TipoGerenteConfiguration : IEntityTypeConfiguration<TipoGerente>
{
    public void Configure(EntityTypeBuilder<TipoGerente> builder)
    {
        builder.ToTable("tipos_gerente");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();
        builder.Property(x => x.Nome).HasMaxLength(TipoGerente.TamanhoMaximoNome).IsRequired();
        builder.Property(x => x.Ativo).IsRequired();

        builder.HasIndex(x => new { x.OrganizacaoId, x.Nome });
    }
}

public class TipoDeProjetoConfiguration : IEntityTypeConfiguration<TipoDeProjeto>
{
    public void Configure(EntityTypeBuilder<TipoDeProjeto> builder)
    {
        builder.ToTable("tipos_projeto");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();
        builder.Property(x => x.Nome).HasMaxLength(TipoDeProjeto.TamanhoMaximoNome).IsRequired();
        builder.Property(x => x.Sigla).HasMaxLength(4).IsRequired();
        builder.Property(x => x.ControlaCustoEVenda).IsRequired();
        builder.Property(x => x.UltimoNumero).IsRequired();
        builder.Property(x => x.Ativo).IsRequired();

        builder.HasMany(x => x.Gerentes).WithOne().HasForeignKey(x => x.TipoDeProjetoId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Gerentes).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.OrganizacaoId, x.Sigla }).IsUnique();
        builder.HasIndex(x => new { x.OrganizacaoId, x.Nome });
    }
}

public class TipoDeProjetoGerenteConfiguration : IEntityTypeConfiguration<TipoDeProjetoGerente>
{
    public void Configure(EntityTypeBuilder<TipoDeProjetoGerente> builder)
    {
        builder.ToTable("tipos_projeto_gerentes");
        builder.HasKey(x => new { x.TipoDeProjetoId, x.TipoGerenteId });

        builder.Property(x => x.Obrigatorio).IsRequired();

        builder.HasIndex(x => x.TipoGerenteId);
    }
}

public class ProjetoGerenteConfiguration : IEntityTypeConfiguration<ProjetoGerente>
{
    public void Configure(EntityTypeBuilder<ProjetoGerente> builder)
    {
        builder.ToTable("projetos_gerentes");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();
        builder.Property(x => x.ProjetoId).IsRequired();
        builder.Property(x => x.TipoGerenteId).IsRequired();
        builder.Property(x => x.ParceiroId).IsRequired();

        builder.HasIndex(x => new { x.ProjetoId, x.TipoGerenteId }).IsUnique();
        builder.HasIndex(x => x.ParceiroId);
        builder.HasIndex(x => x.OrganizacaoId);
    }
}

public class ArquivoPropostaConfiguration : IEntityTypeConfiguration<ArquivoProposta>
{
    public void Configure(EntityTypeBuilder<ArquivoProposta> builder)
    {
        builder.ToTable("arquivos_proposta");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();
        builder.Property(x => x.ProjetoId).IsRequired();
        builder.Property(x => x.Nome).HasMaxLength(ArquivoProposta.TamanhoMaximoNome).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Tamanho).IsRequired();
        builder.Property(x => x.Conteudo).HasColumnType("bytea").IsRequired();

        builder.HasIndex(x => x.ProjetoId).IsUnique();
        builder.HasIndex(x => x.OrganizacaoId);
    }
}
