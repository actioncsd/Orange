using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IVinculoService
{
    Task<VinculosMatrizDto> ObterMatrizAsync(BuscarVinculosQuery query, CancellationToken cancellationToken = default);

    Task<VinculoDto> SalvarAsync(SalvarVinculoCommand comando, CancellationToken cancellationToken = default);

    Task<VinculoDto> AtivarAsync(Guid vinculoId, CancellationToken cancellationToken = default);

    Task<VinculoDto> InativarAsync(Guid vinculoId, CancellationToken cancellationToken = default);

    Task<ResultadoDoLoteDto> VincularEmLoteAsync(VincularEmLoteCommand comando, CancellationToken cancellationToken = default);
}
