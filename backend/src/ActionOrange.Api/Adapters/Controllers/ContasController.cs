using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using AppQueries = ActionOrange.Application.Queries;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/contas")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize(Roles = "AdminGeral,Administrador")]
public class ContasController(IContaService contaService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] BuscaAtivoQuery query, CancellationToken cancellationToken)
        => Ok(await contaService.SearchAsync(new AppQueries.BuscaAtivoQuery(query.Busca, query.Ativo), cancellationToken));

    [HttpPost]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> Create([FromBody] CriarContaCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            var dto = await contaService.CreateAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(GetAll), dto);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> Update(Guid id, [FromBody] AtualizarContaCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await contaService.UpdateAsync(id, comando, cancellationToken));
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
            return Ok(await contaService.AtivarAsync(id, cancellationToken));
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
            return Ok(await contaService.InativarAsync(id, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
