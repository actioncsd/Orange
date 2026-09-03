using ActionOrange.Application.Abstractions;
using ActionOrange.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Context;

public class AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext) : DbContext(options)
{
    public DbSet<Organizacao> Organizacoes => Set<Organizacao>();
    public DbSet<Conta> Contas => Set<Conta>();
    public DbSet<Parceiro> Parceiros => Set<Parceiro>();
    public DbSet<Projeto> Projetos => Set<Projeto>();
    public DbSet<PlanejamentoProjeto> PlanejamentosProjeto => Set<PlanejamentoProjeto>();
    public DbSet<ApontamentoProjeto> ApontamentosProjeto => Set<ApontamentoProjeto>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<ConviteParceiro> ConvitesParceiro => Set<ConviteParceiro>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<Conta>().HasQueryFilter(x => x.OrganizacaoId == tenantContext.OrganizacaoId || tenantContext.EhAdminGeral);
        modelBuilder.Entity<Parceiro>().HasQueryFilter(x => x.OrganizacaoId == tenantContext.OrganizacaoId || tenantContext.EhAdminGeral);
        modelBuilder.Entity<Projeto>().HasQueryFilter(x => x.OrganizacaoId == tenantContext.OrganizacaoId || tenantContext.EhAdminGeral);

        base.OnModelCreating(modelBuilder);
    }
}
