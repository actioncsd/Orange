using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;

namespace ActionOrange.Application.Ports.Inbound;

public interface IApontamentoService
{
    Task<ApontamentoProjetoDto> CreateAsync(CriarApontamentoCommand comando, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApontamentoProjetoDto>> ListAsync(
        Guid? parceiroId, Guid? projetoId, DateOnly? dataInicio, DateOnly? dataFim, CancellationToken cancellationToken = default);

    Task<ResumoHorasDiaDto> GetResumoHorasDiaAsync(Guid parceiroId, DateOnly data, CancellationToken cancellationToken = default);
}
