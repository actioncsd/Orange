using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

/// <summary>Backoffice da plataforma: acompanhar as organizações e suspender ou reativar o acesso a elas.</summary>
public interface IPlataformaService
{
    Task<IReadOnlyList<OrganizacaoPlataformaDto>> ListarOrganizacoesAsync(
        BuscarOrganizacoesPlataformaQuery query, CancellationToken cancellationToken = default);

    Task<OrganizacaoPlataformaDetalheDto> ObterOrganizacaoAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrganizacaoPlataformaDto> SuspenderAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrganizacaoPlataformaDto> ReativarAsync(Guid id, CancellationToken cancellationToken = default);
}
