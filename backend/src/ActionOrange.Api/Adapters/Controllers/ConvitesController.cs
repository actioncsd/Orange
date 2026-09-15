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
[Route("api/convites")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
public class ConvitesController(IConviteService conviteService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Administrador,Gestor")]
    public Task<IActionResult> Enviar([FromBody] EnviarConviteCommand comando, CancellationToken cancellationToken)
        => Executar(async () =>
        {
            var resultado = await conviteService.EnviarAsync(comando, cancellationToken);
            return resultado.AlocadoDiretamente ? Ok(resultado) : StatusCode(StatusCodes.Status201Created, resultado);
        });

    [HttpGet]
    [Authorize(Roles = "Administrador,Gestor")]
    public async Task<IActionResult> GetAll([FromQuery] ConvitesQuery query, CancellationToken cancellationToken)
        => Ok(await conviteService.ListAsync(new BuscarConvitesQuery(query.ProjetoId, query.ApenasPendentes), cancellationToken));

    [HttpPatch("{id:guid}/reenviar")]
    [Authorize(Roles = "Administrador,Gestor")]
    public Task<IActionResult> Reenviar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await conviteService.ReenviarAsync(id, cancellationToken)));

    [HttpPatch("{id:guid}/cancelar")]
    [Authorize(Roles = "Administrador,Gestor")]
    public Task<IActionResult> Cancelar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await conviteService.CancelarAsync(id, cancellationToken)));

    // Endpoints do convidado: anônimos, localizados pelo token do e-mail. Os de aceite recebem credenciais,
    // então têm limite de tentativas (e não usam antiforgery, pois ainda não há sessão).
    [HttpGet("{token}")]
    [AllowAnonymous]
    public Task<IActionResult> ObterParaAceite(string token, CancellationToken cancellationToken)
        => Executar(async () => Ok(await conviteService.ObterParaAceiteAsync(token, cancellationToken)));

    [HttpPost("{token}/aceitar-nova-conta")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting(PoliticasDeAcesso.LimiteAutenticacao)]
    public Task<IActionResult> AceitarComNovaConta(string token, [FromBody] AceitarConviteComNovaContaCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await conviteService.AceitarComNovaContaAsync(token, comando, cancellationToken)));

    [HttpPost("{token}/aceitar-conta-existente")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting(PoliticasDeAcesso.LimiteAutenticacao)]
    public Task<IActionResult> AceitarComContaExistente(
        string token, [FromBody] AceitarConviteComContaExistenteCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await conviteService.AceitarComContaExistenteAsync(token, comando, cancellationToken)));

    private async Task<IActionResult> Executar(Func<Task<IActionResult>> acao)
    {
        try
        {
            return await acao();
        }
        catch (AcessoNegadoException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
