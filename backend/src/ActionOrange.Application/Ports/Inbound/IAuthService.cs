using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;

namespace ActionOrange.Application.Ports.Inbound;

public interface IAuthService
{
    Task<LoginResultDto> LoginAsync(LoginCommand comando, CancellationToken cancellationToken = default);

    Task<UsuarioDto> RegisterPrimeiroAdministradorAsync(RegistrarPrimeiroAdministradorCommand comando, CancellationToken cancellationToken = default);
}
