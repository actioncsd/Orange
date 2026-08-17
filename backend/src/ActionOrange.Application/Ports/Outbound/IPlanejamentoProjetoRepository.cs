using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IPlanejamentoProjetoRepository
{
    Task AddAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default);
    Task UpdateAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default);
    Task<PlanejamentoProjeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PlanejamentoProjeto?> GetVinculoAtivoAsync(Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlanejamentoProjeto>> GetByProjetoIdAsync(Guid projetoId, CancellationToken cancellationToken = default);
}
