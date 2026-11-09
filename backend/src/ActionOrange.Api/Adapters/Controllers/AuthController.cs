using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService) : ApiControllerBase
{
    // Login e cadastro não têm sessão para proteger com antiforgery: dependem do corpo JSON (que exige preflight de CORS
    // entre origens), do SameSite do cookie e do limite de tentativas.
    [HttpPost("login")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting(PoliticasDeAcesso.LimiteAutenticacao)]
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

    [HttpPost("cadastro")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting(PoliticasDeAcesso.LimiteAutenticacao)]
    public async Task<IActionResult> Cadastrar([FromBody] CadastrarOrganizacaoCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await authService.CadastrarOrganizacaoAsync(comando, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, resultado);
        }
        catch (CampoInvalidoException ex)
        {
            return CampoInvalido(ex);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Token antiforgery da identidade atual (anônima ou autenticada). O front envia o valor no cabeçalho
    /// <c>X-XSRF-TOKEN</c> em toda requisição que altera dados.
    /// </summary>
    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult ObterTokenCsrf([FromServices] IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { token = tokens.RequestToken });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await authService.ObterSessaoAtualAsync(cancellationToken));
        }
        catch (DomainException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }

    [HttpPost("trocar-organizacao")]
    [Authorize]
    public async Task<IActionResult> TrocarOrganizacao([FromBody] TrocarOrganizacaoCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await authService.TrocarOrganizacaoAsync(comando, cancellationToken));
        }
        catch (DomainException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await authService.SairAsync(cancellationToken);
        return NoContent();
    }
}
