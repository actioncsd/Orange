using System.Linq.Expressions;
using ActionOrange.Application.Abstractions;
using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Entities;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Context;

public class AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Organizacao> Organizacoes => Set<Organizacao>();
    public DbSet<Conta> Contas => Set<Conta>();
    public DbSet<Parceiro> Parceiros => Set<Parceiro>();
    public DbSet<Projeto> Projetos => Set<Projeto>();
    public DbSet<PlanejamentoProjeto> PlanejamentosProjeto => Set<PlanejamentoProjeto>();
    public DbSet<ApontamentoProjeto> ApontamentosProjeto => Set<ApontamentoProjeto>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Convite> Convites => Set<Convite>();
    public DbSet<TipoGerente> TiposGerente => Set<TipoGerente>();
    public DbSet<TipoDeProjeto> TiposDeProjeto => Set<TipoDeProjeto>();
    public DbSet<ProjetoGerente> ProjetosGerentes => Set<ProjetoGerente>();
    public DbSet<ArquivoProposta> ArquivosProposta => Set<ArquivoProposta>();

    /// <summary>
    /// Organização do usuário autenticado. Lida a cada consulta (o EF parametriza membros do DbContext nos filtros),
    /// então requisições anônimas enxergam nenhum dado de tenant — fluxos anônimos precisam usar IgnoreQueryFilters.
    /// </summary>
    public Guid OrganizacaoIdAtual => tenantContext.OrganizacaoId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        AplicarFiltroDeTenant(modelBuilder);

        base.OnModelCreating(modelBuilder);
    }

    private void AplicarFiltroDeTenant(ModelBuilder modelBuilder)
    {
        var entidadesDeTenant = modelBuilder.Model.GetEntityTypes()
            .Where(tipo => typeof(ITenantEntity).IsAssignableFrom(tipo.ClrType));

        foreach (var entidade in entidadesDeTenant)
        {
            // e => e.OrganizacaoId == this.OrganizacaoIdAtual
            var parametro = Expression.Parameter(entidade.ClrType, "e");
            var filtro = Expression.Lambda(
                Expression.Equal(
                    Expression.Property(parametro, nameof(ITenantEntity.OrganizacaoId)),
                    Expression.Property(Expression.Constant(this), nameof(OrganizacaoIdAtual))),
                parametro);

            modelBuilder.Entity(entidade.ClrType).HasQueryFilter(filtro);
        }
    }
}
