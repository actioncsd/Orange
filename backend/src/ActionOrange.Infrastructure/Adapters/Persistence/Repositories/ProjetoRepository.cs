using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ProjetoRepository(AppDbContext context) : IProjetoRepository
{
    public async Task AddAsync(Projeto projeto, CancellationToken cancellationToken = default)
        => await context.Projetos.AddAsync(projeto, cancellationToken);

    public Task UpdateAsync(Projeto projeto, CancellationToken cancellationToken = default)
    {
        context.Projetos.Update(projeto);
        return Task.CompletedTask;
    }

    public async Task<Projeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Projetos.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    // Ignora o filtro de tenant. Uso restrito: aceite de convite (anônimo) e área pessoal, que conferem o vínculo do usuário.
    public async Task<Projeto?> GetByIdIgnorandoTenantAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Projetos.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Projeto>> SearchAsync(FiltroProjeto filtro, CancellationToken cancellationToken = default)
    {
        var query = context.Projetos.AsNoTracking().AsQueryable();

        if (filtro.ContaId is not null)
            query = query.Where(x => x.ContaId == filtro.ContaId);

        if (filtro.GerenteResponsavelId is not null)
        {
            var gerenteId = filtro.GerenteResponsavelId;
            query = query.Where(x => x.GerenteResponsavelId == gerenteId
                || context.ProjetosGerentes.Any(g => g.ProjetoId == x.Id && g.ParceiroId == gerenteId));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Busca))
        {
            var termo = filtro.Busca.Trim().ToLower();
            query = query.Where(x => x.Nome.ToLower().Contains(termo) || x.CodigoProjeto.ToLower().Contains(termo));
        }

        if (filtro.Ativo is not null)
            query = query.Where(x => x.Ativo == filtro.Ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Projeto>> ListarDaOrganizacaoAsync(Guid organizacaoId, CancellationToken cancellationToken = default)
        => await context.Projetos.Where(x => x.OrganizacaoId == organizacaoId).ToListAsync(cancellationToken);
    public async Task<bool> ExisteComCodigoAsync(string codigoProjeto, Guid? ignorarProjetoId = null, CancellationToken cancellationToken = default)
    {
        var codigo = codigoProjeto.Trim();
        return await context.Projetos.AnyAsync(x => x.CodigoProjeto == codigo && x.Id != ignorarProjetoId, cancellationToken);
    }

    public async Task<bool> ExisteAtivoComGerenteAsync(Guid parceiroId, CancellationToken cancellationToken = default)
        => await context.Projetos.AnyAsync(
            x => x.Ativo && (x.GerenteResponsavelId == parceiroId
                || context.ProjetosGerentes.Any(g => g.ProjetoId == x.Id && g.ParceiroId == parceiroId)),
            cancellationToken);
}
