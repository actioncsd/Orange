using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IConviteService
{
    /// <summary>Convida para a organização ativa (e opcionalmente para um projeto). Membro ativo é alocado direto.</summary>
    Task<ResultadoEnvioConviteDto> EnviarAsync(EnviarConviteCommand comando, CancellationToken cancellationToken = default);

    Task<ConviteDto> ReenviarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ConviteDto> CancelarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConviteDto>> ListAsync(BuscarConvitesQuery query, CancellationToken cancellationToken = default);

    Task<ConviteParaAceiteDto> ObterParaAceiteAsync(string token, CancellationToken cancellationToken = default);

    Task<SessaoDto> AceitarComNovaContaAsync(string token, AceitarConviteComNovaContaCommand comando, CancellationToken cancellationToken = default);

    Task<SessaoDto> AceitarComContaExistenteAsync(string token, AceitarConviteComContaExistenteCommand comando, CancellationToken cancellationToken = default);
}
