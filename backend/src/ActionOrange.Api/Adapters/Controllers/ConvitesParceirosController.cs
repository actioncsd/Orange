using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/convites-parceiros")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
public class ConvitesParceirosController(IConviteParceiroService conviteService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> Enviar([FromBody] EnviarConviteParceiroCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            var dto = await conviteService.EnviarAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(GetAll), new { projetoId = dto.ProjetoId }, dto);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> GetAll([FromQuery] ConvitesQuery query, CancellationToken cancellationToken)
        => Ok(await conviteService.ListAsync(new BuscarConvitesQuery(query.ProjetoId), cancellationToken));

    [HttpPatch("{id:guid}/reenviar")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> Reenviar(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await conviteService.ReenviarAsync(id, cancellationToken));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("validar/{token}")]
    [AllowAnonymous]
    public async Task<IActionResult> Validar(string token, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await conviteService.ValidarTokenAsync(token, cancellationToken));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("aceitar")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting(PoliticasDeAcesso.LimiteAutenticacao)]
    public async Task<IActionResult> Aceitar([FromBody] AceitarConviteParceiroCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await conviteService.AceitarAsync(comando, cancellationToken));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
