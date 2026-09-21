using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IApontamentoProjetoRepository
{
    Task AddAsync(ApontamentoProjeto apontamento, CancellationToken cancellationToken = default);
}
