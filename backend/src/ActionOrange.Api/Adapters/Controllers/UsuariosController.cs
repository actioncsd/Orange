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
[Route("api/usuarios")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize(Roles = "AdminGeral,Administrador")]
public class UsuariosController(IUsuarioService usuarioService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] BuscaAtivoQuery query, CancellationToken cancellationToken)
        => Ok(await usuarioService.SearchAsync(new AppQueries.BuscaAtivoQuery(query.Busca, query.Ativo), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CriarUsuarioCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            var dto = await usuarioService.CreateAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(GetAll), dto);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] AtualizarUsuarioCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await usuarioService.UpdateAsync(id, comando, cancellationToken));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("{id:guid}/ativar")]
    public async Task<IActionResult> Ativar(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await usuarioService.AtivarAsync(id, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPatch("{id:guid}/inativar")]
    public async Task<IActionResult> Inativar(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await usuarioService.InativarAsync(id, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
