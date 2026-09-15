using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IPlanejamentoProjetoRepository
{
    Task AddAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default);
    Task UpdateAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default);
    Task<PlanejamentoProjeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PlanejamentoProjeto?> GetVinculoAtivoAsync(Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default);

    /// <summary>Alocação (ativa ou não) do parceiro no projeto, com organização explícita e sem o filtro de tenant.</summary>
    Task<PlanejamentoProjeto?> GetDoParceiroNoProjetoAsync(
        Guid organizacaoId, Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlanejamentoProjeto>> GetByProjetoIdAsync(Guid projetoId, CancellationToken cancellationToken = default);
}
