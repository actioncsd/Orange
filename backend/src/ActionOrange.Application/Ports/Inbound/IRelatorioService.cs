using ActionOrange.Application.DTOs;

namespace ActionOrange.Application.Ports.Inbound;

public interface IRelatorioService
{
    Task<RelatorioProjetoDto> ObterRelatorioProjetoAsync(
        Guid projetoId, DateOnly dataInicio, DateOnly dataFim, Guid? parceiroId = null, CancellationToken cancellationToken = default);

    Task<RelatorioParceiroDto> ObterRelatorioParceiroAsync(
        Guid parceiroId, DateOnly dataInicio, DateOnly dataFim, Guid? projetoId = null, CancellationToken cancellationToken = default);
}
