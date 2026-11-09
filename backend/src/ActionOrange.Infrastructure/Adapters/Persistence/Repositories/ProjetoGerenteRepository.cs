using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ProjetoGerenteRepository(AppDbContext context) : IProjetoGerenteRepository
{
    public async Task AddAsync(ProjetoGerente gerente, CancellationToken cancellationToken = default)
        => await context.ProjetosGerentes.AddAsync(gerente, cancellationToken);

    public Task RemoveAsync(ProjetoGerente gerente, CancellationToken cancellationToken = default)
    {
        context.ProjetosGerentes.Remove(gerente);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ProjetoGerente>> ListarDoProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default)
        => await context.ProjetosGerentes.Where(x => x.ProjetoId == projetoId).ToListAsync(cancellationToken);

    public async Task<bool> ParceiroEhGerenteAsync(Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default)
        => await context.ProjetosGerentes.AnyAsync(x => x.ProjetoId == projetoId && x.ParceiroId == parceiroId, cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListarProjetosDoGerenteAsync(Guid parceiroId, CancellationToken cancellationToken = default)
        => await context.ProjetosGerentes.AsNoTracking().Where(x => x.ParceiroId == parceiroId).Select(x => x.ProjetoId).ToListAsync(cancellationToken);
}
