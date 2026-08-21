using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IUsuarioService
{
    Task<UsuarioDto> CreateAsync(CriarUsuarioCommand comando, CancellationToken cancellationToken = default);

    Task<UsuarioDto> UpdateAsync(Guid id, AtualizarUsuarioCommand comando, CancellationToken cancellationToken = default);

    Task<UsuarioDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<UsuarioDto> InativarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UsuarioDto>> SearchAsync(BuscaAtivoQuery query, CancellationToken cancellationToken = default);
}
