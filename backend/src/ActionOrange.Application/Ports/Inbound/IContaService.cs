using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;

namespace ActionOrange.Application.Ports.Inbound;

public interface IContaService
{
    Task<ContaDto> CreateAsync(CriarContaCommand comando, CancellationToken cancellationToken = default);

    Task<ContaDto> UpdateAsync(Guid id, AtualizarContaCommand comando, CancellationToken cancellationToken = default);

    Task<ContaDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ContaDto> InativarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ContaDto>> SearchAsync(string? busca, bool? ativo, CancellationToken cancellationToken = default);
}
