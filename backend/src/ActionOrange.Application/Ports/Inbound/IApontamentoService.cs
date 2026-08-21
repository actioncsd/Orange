using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IApontamentoService
{
    Task<ApontamentoProjetoDto> CreateAsync(CriarApontamentoCommand comando, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApontamentoProjetoDto>> ListAsync(ListarApontamentosQuery query, CancellationToken cancellationToken = default);

    Task<ResumoHorasDiaDto> GetResumoHorasDiaAsync(Guid parceiroId, DateOnly data, CancellationToken cancellationToken = default);
}
