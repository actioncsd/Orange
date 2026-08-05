using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class PlanejamentoProjetoRepository(AppDbContext context) : IPlanejamentoProjetoRepository
{
    public async Task AddAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default)
    {
        await context.PlanejamentosProjeto.AddAsync(planejamento, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default)
    {
        context.PlanejamentosProjeto.Update(planejamento);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PlanejamentoProjeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.PlanejamentosProjeto.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<PlanejamentoProjeto?> GetVinculoAtivoAsync(Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default)
        => await context.PlanejamentosProjeto
            .FirstOrDefaultAsync(x => x.ProjetoId == projetoId && x.ParceiroId == parceiroId && x.Ativo, cancellationToken);

    public async Task<IReadOnlyList<PlanejamentoProjeto>> GetByProjetoIdAsync(Guid projetoId, CancellationToken cancellationToken = default)
        => await context.PlanejamentosProjeto.AsNoTracking().Where(x => x.ProjetoId == projetoId).ToListAsync(cancellationToken);
}
