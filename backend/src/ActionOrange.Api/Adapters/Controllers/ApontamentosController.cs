using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/apontamentos")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize(Roles = "AdminGeral,Administrador,Gestor,Colaborador")]
public class ApontamentosController(IApontamentoService apontamentoService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ApontamentosQuery query, CancellationToken cancellationToken)
    {
        var parceiroId = User.EhParceiro() ? User.ParceiroId() : query.ParceiroId;

        try
        {
            var consulta = new ListarApontamentosQuery(parceiroId, query.ProjetoId, query.DataInicio, query.DataFim);
            return Ok(await apontamentoService.ListAsync(consulta, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpGet("resumo-dia")]
    public async Task<IActionResult> GetResumoDia([FromQuery] Guid parceiroId, [FromQuery] DateOnly data, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await apontamentoService.GetResumoHorasDiaAsync(ResolverParceiroId(parceiroId), data, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CriarApontamentoCommand comandoDoCliente, CancellationToken cancellationToken)
    {
        var comando = comandoDoCliente with { ParceiroId = ResolverParceiroId(comandoDoCliente.ParceiroId) };

        try
        {
            var dto = await apontamentoService.CreateAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(GetAll), new { id = dto.Id }, dto);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private Guid ResolverParceiroId(Guid parceiroIdDoRequest)
        => User.EhParceiro() ? User.ParceiroId() ?? Guid.Empty : parceiroIdDoRequest;
}
