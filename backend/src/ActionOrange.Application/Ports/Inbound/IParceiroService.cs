using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IParceiroService
{
    Task<ParceiroDto> CreateAsync(CriarParceiroCommand comando, CancellationToken cancellationToken = default);

    Task<ParceiroDto> UpdateAsync(Guid id, AtualizarParceiroCommand comando, CancellationToken cancellationToken = default);

    Task<ParceiroDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ParceiroDto> InativarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ParceiroDto>> SearchAsync(BuscaAtivoQuery query, CancellationToken cancellationToken = default);
}
