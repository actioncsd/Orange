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

    public async Task<IReadOnlyList<ApontamentoProjeto>> GetByFiltrosAsync(
        Guid? parceiroId, Guid? projetoId, DateOnly? dataInicio, DateOnly? dataFim, Guid? organizacaoId, CancellationToken cancellationToken = default)
    {
        var query = context.ApontamentosProjeto.AsNoTracking().AsQueryable();

        if (parceiroId is not null)
            query = query.Where(x => x.ParceiroId == parceiroId);

        if (projetoId is not null)
            query = query.Where(x => x.ProjetoId == projetoId);

        if (organizacaoId is not null)
            query = query.Where(x => x.OrganizacaoId == organizacaoId);

        if (dataInicio is not null)
            query = query.Where(x => x.DataApontamento >= dataInicio);

        if (dataFim is not null)
            query = query.Where(x => x.DataApontamento <= dataFim);

        return await query.OrderByDescending(x => x.DataApontamento).ToListAsync(cancellationToken);
    }
}
