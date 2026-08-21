using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ApontamentoProjetoRepository(AppDbContext context) : IApontamentoProjetoRepository
{
    public async Task AddAsync(ApontamentoProjeto apontamento, CancellationToken cancellationToken = default)
    {
        await context.ApontamentosProjeto.AddAsync(apontamento, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApontamentoProjeto>> GetByParceiroEDataAsync(Guid parceiroId, DateOnly data, CancellationToken cancellationToken = default)
        => await context.ApontamentosProjeto
            .AsNoTracking()
            .Where(x => x.ParceiroId == parceiroId && x.DataApontamento == data)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ApontamentoProjeto>> GetByFiltrosAsync(FiltroApontamento filtro, CancellationToken cancellationToken = default)
    {
        var query = context.ApontamentosProjeto.AsNoTracking().AsQueryable();

        if (filtro.ParceiroId is not null)
            query = query.Where(x => x.ParceiroId == filtro.ParceiroId);

        if (filtro.ProjetoId is not null)
            query = query.Where(x => x.ProjetoId == filtro.ProjetoId);

        if (filtro.OrganizacaoId is not null)
            query = query.Where(x => x.OrganizacaoId == filtro.OrganizacaoId);

        if (filtro.DataInicio is not null)
            query = query.Where(x => x.DataApontamento >= filtro.DataInicio);

        if (filtro.DataFim is not null)
            query = query.Where(x => x.DataApontamento <= filtro.DataFim);

        return await query.OrderByDescending(x => x.DataApontamento).ToListAsync(cancellationToken);
    }
}
