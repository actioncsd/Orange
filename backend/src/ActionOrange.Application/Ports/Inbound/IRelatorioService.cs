using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IRelatorioService
{
    Task<RelatorioProjetoDto> ObterRelatorioProjetoAsync(ObterRelatorioProjetoQuery query, CancellationToken cancellationToken = default);

    Task<RelatorioParceiroDto> ObterRelatorioParceiroAsync(ObterRelatorioParceiroQuery query, CancellationToken cancellationToken = default);
}
