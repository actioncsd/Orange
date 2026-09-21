using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

/// <summary>Área pessoal: junta todas as organizações do usuário e não depende da organização ativa da sessão.</summary>
[ApiController]
[Route("api/me")]
[Authorize]
public class MinhaAreaController(IMinhaAreaService minhaAreaService) : ControllerBase
{
    [HttpGet("projetos")]
    public async Task<IActionResult> Projetos(CancellationToken cancellationToken)
        => Ok(await minhaAreaService.ListarProjetosAsync(cancellationToken));

    [HttpGet("apontamentos")]
    public async Task<IActionResult> Apontamentos([FromQuery] DateOnly? dataInicio, [FromQuery] DateOnly? dataFim, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await minhaAreaService.ListarApontamentosAsync(new ListarMeusApontamentosQuery(dataInicio, dataFim), cancellationToken));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("apontamentos")]
    public async Task<IActionResult> RegistrarApontamento([FromBody] RegistrarMeuApontamentoCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            var apontamento = await minhaAreaService.RegistrarApontamentoAsync(comando, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, apontamento);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("resumo-dia")]
    public async Task<IActionResult> ResumoDoDia([FromQuery] DateOnly data, CancellationToken cancellationToken)
        => Ok(await minhaAreaService.ObterResumoDoDiaAsync(data, cancellationToken));
}
