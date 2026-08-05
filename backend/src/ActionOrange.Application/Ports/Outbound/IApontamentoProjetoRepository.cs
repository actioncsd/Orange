using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IApontamentoProjetoRepository
{
    Task AddAsync(ApontamentoProjeto apontamento, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApontamentoProjeto>> GetByParceiroEDataAsync(Guid parceiroId, DateOnly data, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApontamentoProjeto>> GetByFiltrosAsync(
        Guid? parceiroId, Guid? projetoId, DateOnly? dataInicio, DateOnly? dataFim, Guid? organizacaoId, CancellationToken cancellationToken = default);
}
