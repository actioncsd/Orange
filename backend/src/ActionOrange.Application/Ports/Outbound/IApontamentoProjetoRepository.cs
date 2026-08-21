using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public record FiltroApontamento(Guid? ParceiroId, Guid? ProjetoId, DateOnly? DataInicio, DateOnly? DataFim, Guid? OrganizacaoId);

public interface IApontamentoProjetoRepository
{
    Task AddAsync(ApontamentoProjeto apontamento, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApontamentoProjeto>> GetByParceiroEDataAsync(Guid parceiroId, DateOnly data, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApontamentoProjeto>> GetByFiltrosAsync(FiltroApontamento filtro, CancellationToken cancellationToken = default);
}
