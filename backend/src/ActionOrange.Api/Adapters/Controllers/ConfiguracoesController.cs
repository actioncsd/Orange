using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/configuracoes/tipos-gerente")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize(Roles = Perfis.AdministradorOuGestor)]
public class TiposGerenteController(ITipoGerenteService tipoGerenteService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ConfiguracaoQuery query, CancellationToken cancellationToken)
        => Ok(await tipoGerenteService.ListarAsync(query.Ativo, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Create([FromBody] CriarTipoGerenteCommand comando, CancellationToken cancellationToken)
        => Executar(async () => StatusCode(StatusCodes.Status201Created, await tipoGerenteService.CreateAsync(comando, cancellationToken)));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Update(Guid id, [FromBody] AtualizarTipoGerenteCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await tipoGerenteService.UpdateAsync(id, comando, cancellationToken)));

    [HttpPatch("{id:guid}/ativar")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Ativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await tipoGerenteService.AtivarAsync(id, cancellationToken)));

    [HttpPatch("{id:guid}/inativar")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Inativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await tipoGerenteService.InativarAsync(id, cancellationToken)));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        => Executar(async () =>
        {
            await tipoGerenteService.ExcluirAsync(id, cancellationToken);
            return NoContent();
        });
}

[ApiController]
[Route("api/configuracoes/tipos-projeto")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize(Roles = Perfis.AdministradorOuGestor)]
public class TiposDeProjetoController(ITipoDeProjetoService tipoDeProjetoService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ConfiguracaoQuery query, CancellationToken cancellationToken)
        => Ok(await tipoDeProjetoService.ListarAsync(query.Ativo, cancellationToken));

    [HttpGet("{id:guid}")]
    public Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await tipoDeProjetoService.ObterAsync(id, cancellationToken)));

    [HttpGet("{id:guid}/proximo-codigo")]
    public Task<IActionResult> GetProximoCodigo(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await tipoDeProjetoService.ProximoCodigoAsync(id, cancellationToken)));

    [HttpPost]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Create([FromBody] CriarTipoDeProjetoCommand comando, CancellationToken cancellationToken)
        => Executar(async () =>
        {
            var dto = await tipoDeProjetoService.CreateAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
        });

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Update(Guid id, [FromBody] AtualizarTipoDeProjetoCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await tipoDeProjetoService.UpdateAsync(id, comando, cancellationToken)));

    [HttpPatch("{id:guid}/ativar")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Ativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await tipoDeProjetoService.AtivarAsync(id, cancellationToken)));

    [HttpPatch("{id:guid}/inativar")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Inativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await tipoDeProjetoService.InativarAsync(id, cancellationToken)));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        => Executar(async () =>
        {
            await tipoDeProjetoService.ExcluirAsync(id, cancellationToken);
            return NoContent();
        });
}
