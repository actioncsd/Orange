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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Rede de segurança contra vazamento entre organizações: mesmo que um repositório esqueça
        // de filtrar por OrganizacaoId, o EF nunca devolve linhas de outro tenant.
        // Organizacao e Usuario ficam de fora: são a raiz do tenant e precisam ser consultáveis
        // antes de existir um tenant resolvido (login, cadastro de organização/primeiro admin).
        // PlanejamentoProjeto e ApontamentoProjeto também ficam de fora do filtro global: são as
        // tabelas onde o cruzamento entre organizações é uma feature (Parceiro atuando em Projeto
        // de outra organização) — nelas a autorização é feita explicitamente no Service (vínculo
        // ativo + identidade do Parceiro), porque "OrganizacaoId da linha" ali é a organização do
        // Projeto, não necessariamente a organização "dona" do Parceiro que lançou a hora.
        modelBuilder.Entity<Conta>().HasQueryFilter(x => x.OrganizacaoId == tenantContext.OrganizacaoId || tenantContext.EhAdminGeral);
        modelBuilder.Entity<Parceiro>().HasQueryFilter(x => x.OrganizacaoId == tenantContext.OrganizacaoId || tenantContext.EhAdminGeral);
        modelBuilder.Entity<Projeto>().HasQueryFilter(x => x.OrganizacaoId == tenantContext.OrganizacaoId || tenantContext.EhAdminGeral);

        base.OnModelCreating(modelBuilder);
    }
}
