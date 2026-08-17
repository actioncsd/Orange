using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await authService.LoginAsync(comando, cancellationToken));
        }
        catch (DomainException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }

    [HttpPost("registrar-administrador")]
    public async Task<IActionResult> RegistrarPrimeiroAdministrador(
        [FromBody] RegistrarPrimeiroAdministradorCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            var usuario = await authService.RegisterPrimeiroAdministradorAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(Login), usuario);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
