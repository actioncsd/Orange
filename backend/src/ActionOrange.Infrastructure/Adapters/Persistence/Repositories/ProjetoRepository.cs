using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ProjetoRepository(AppDbContext context) : IProjetoRepository
{
    public async Task AddAsync(Projeto projeto, CancellationToken cancellationToken = default)
    {
        await context.Projetos.AddAsync(projeto, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Projeto projeto, CancellationToken cancellationToken = default)
    {
        context.Projetos.Update(projeto);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Projeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Projetos.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<Projeto?> GetByIdEntreOrganizacoesAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Projetos.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Projeto>> SearchAsync(Guid? contaId, string? busca, bool? ativo, CancellationToken cancellationToken = default)
    {
        var query = context.Projetos.AsNoTracking().AsQueryable();

        if (contaId is not null)
            query = query.Where(x => x.ContaId == contaId);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim().ToLower();
            query = query.Where(x => x.Nome.ToLower().Contains(termo) || x.CodigoProjeto.ToLower().Contains(termo));
        }

        if (ativo is not null)
            query = query.Where(x => x.Ativo == ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Projeto>> SearchVinculadosAoParceiroAsync(
        Guid parceiroId, Guid? contaId, string? busca, bool? ativo, CancellationToken cancellationToken = default)
    {
        // Só o vínculo ATIVO autoriza o Parceiro a atuar no projeto — um vínculo encerrado não deve
        // mais aparecer aqui (mesmo gate usado para autorizar o apontamento de horas).
        var projetosVinculadosIds = context.PlanejamentosProjeto
            .Where(v => v.ParceiroId == parceiroId && v.Ativo)
            .Select(v => v.ProjetoId);

        // Projeto inativo nunca deve aparecer aqui, mesmo com vínculo ativo — o filtro abaixo é
        // incondicional, independente do parâmetro `ativo` de busca (que só refina ainda mais).
        var query = context.Projetos.IgnoreQueryFilters().AsNoTracking()
            .Where(x => projetosVinculadosIds.Contains(x.Id) && x.Ativo);

        if (contaId is not null)
            query = query.Where(x => x.ContaId == contaId);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim().ToLower();
            query = query.Where(x => x.Nome.ToLower().Contains(termo) || x.CodigoProjeto.ToLower().Contains(termo));
        }

        if (ativo is not null)
            query = query.Where(x => x.Ativo == ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }
}
