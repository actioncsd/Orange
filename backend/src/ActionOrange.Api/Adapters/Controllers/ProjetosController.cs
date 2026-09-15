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
[Route("api/projetos")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize]
public class ProjetosController(IProjetoService projetoService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ProjetosQuery query, CancellationToken cancellationToken)
        => Ok(await projetoService.SearchAsync(new BuscarProjetosQuery(query.ContaId, query.Busca, query.Ativo), cancellationToken));

    [HttpPost]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> Create([FromBody] CriarProjetoCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            var dto = await projetoService.CreateAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(GetAll), new { id = dto.Id }, dto);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> Update(Guid id, [FromBody] AtualizarProjetoCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await projetoService.UpdateAsync(id, comando, cancellationToken));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("{id:guid}/ativar")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> Ativar(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await projetoService.AtivarAsync(id, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPatch("{id:guid}/inativar")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> Inativar(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await projetoService.InativarAsync(id, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpGet("{projetoId:guid}/planejamentos")]
    public async Task<IActionResult> GetPlanejamentos(Guid projetoId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await projetoService.ListPlanejamentosAsync(projetoId, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPost("{projetoId:guid}/planejamentos")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> CreatePlanejamento(Guid projetoId, [FromBody] CriarPlanejamentoCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            var dto = await projetoService.CreatePlanejamentoAsync(projetoId, comando, cancellationToken);
            return CreatedAtAction(nameof(GetPlanejamentos), new { projetoId }, dto);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("planejamentos/{planejamentoId:guid}")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> UpdatePlanejamento(Guid planejamentoId, [FromBody] AtualizarPlanejamentoCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await projetoService.UpdatePlanejamentoAsync(planejamentoId, comando, cancellationToken));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("planejamentos/{planejamentoId:guid}/ativar")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> AtivarPlanejamento(Guid planejamentoId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await projetoService.AtivarPlanejamentoAsync(planejamentoId, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPatch("planejamentos/{planejamentoId:guid}/inativar")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> InativarPlanejamento(Guid planejamentoId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await projetoService.InativarPlanejamentoAsync(planejamentoId, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
