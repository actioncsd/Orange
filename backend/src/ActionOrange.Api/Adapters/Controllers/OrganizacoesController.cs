using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/organizacoes")]
public class OrganizacoesController(IOrganizacaoService organizacaoService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "AdminGeral")]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => Ok(await organizacaoService.ListAsync(cancellationToken));

    [HttpGet("atual")]
    [Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
    [Authorize(Roles = Perfis.Todos)]
    public async Task<IActionResult> GetAtual(CancellationToken cancellationToken)
        => Ok(await organizacaoService.GetAtualAsync(cancellationToken));

    // Qualquer usuário autenticado pode abrir uma nova organização (e vira Administrador dela).
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CriarOrganizacaoCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            var dto = await organizacaoService.CreateAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(GetAll), new { id = dto.Id }, dto);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
    [Authorize(Roles = Perfis.Administrador)]
    public async Task<IActionResult> Update(Guid id, [FromBody] AtualizarOrganizacaoCommand comando, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await organizacaoService.UpdateAsync(id, comando, cancellationToken));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
