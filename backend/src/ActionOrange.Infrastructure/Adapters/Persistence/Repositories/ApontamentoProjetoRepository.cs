using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ApontamentoProjetoRepository(AppDbContext context) : IApontamentoProjetoRepository
{
    public async Task AddAsync(ApontamentoProjeto apontamento, CancellationToken cancellationToken = default)
        => await context.ApontamentosProjeto.AddAsync(apontamento, cancellationToken);
}
