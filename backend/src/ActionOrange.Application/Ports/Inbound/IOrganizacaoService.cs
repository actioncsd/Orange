using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;

namespace ActionOrange.Application.Ports.Inbound;

public interface IOrganizacaoService
{
    Task<OrganizacaoDto> CreateAsync(CriarOrganizacaoCommand comando, CancellationToken cancellationToken = default);

    Task<OrganizacaoDto> UpdateAsync(Guid id, AtualizarOrganizacaoCommand comando, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizacaoDto>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Organização do usuário autenticado — nunca de outra, independentemente do perfil.</summary>
    Task<OrganizacaoDto> GetAtualAsync(CancellationToken cancellationToken = default);
}
