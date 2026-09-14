using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;

namespace ActionOrange.Application.Ports.Inbound;

public interface IAuthService
{
    Task<LoginResultDto> LoginAsync(LoginCommand comando, CancellationToken cancellationToken = default);

    Task<CadastroOrganizacaoResultDto> CadastrarOrganizacaoAsync(CadastrarOrganizacaoCommand comando, CancellationToken cancellationToken = default);
}
