using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IConviteParceiroService
{
    Task<ConviteParceiroDto> EnviarAsync(EnviarConviteParceiroCommand comando, CancellationToken cancellationToken = default);

    Task<ConviteParceiroDto> ReenviarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConviteParceiroDto>> ListAsync(BuscarConvitesQuery query, CancellationToken cancellationToken = default);

    Task<ValidarConviteDto> ValidarTokenAsync(string token, CancellationToken cancellationToken = default);

    Task<LoginResultDto> AceitarAsync(AceitarConviteParceiroCommand comando, CancellationToken cancellationToken = default);
}
