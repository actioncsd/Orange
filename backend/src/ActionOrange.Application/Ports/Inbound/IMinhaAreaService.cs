using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

/// <summary>Área pessoal do usuário, consolidada entre todas as organizações em que ele tem vínculo ativo.</summary>
public interface IMinhaAreaService
{
    Task<IReadOnlyList<MeuProjetoDto>> ListarProjetosAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MeuApontamentoDto>> ListarApontamentosAsync(ListarMeusApontamentosQuery query, CancellationToken cancellationToken = default);

    Task<MeuApontamentoDto> RegistrarApontamentoAsync(RegistrarMeuApontamentoCommand comando, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ResumoDiaOrganizacaoDto>> ObterResumoDoDiaAsync(DateOnly data, CancellationToken cancellationToken = default);
}
