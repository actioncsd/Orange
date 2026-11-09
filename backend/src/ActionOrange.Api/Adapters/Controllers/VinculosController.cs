using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/vinculos")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize(Roles = Perfis.AdministradorOuGestor)]
public class VinculosController(IVinculoService vinculoService) : ApiControllerBase
{
    [HttpGet]
    public Task<IActionResult> GetMatriz([FromQuery] VinculosQuery query, CancellationToken cancellationToken)
        => Executar(async () => Ok(await vinculoService.ObterMatrizAsync(
            new BuscarVinculosQuery(
                query.ProjetoId, query.ParceiroId, query.TipoDeProjetoId, query.Ativo, query.Busca, query.Visao, query.Pagina, query.Tamanho),
            cancellationToken)));

    [HttpPut]
    public Task<IActionResult> Salvar([FromBody] SalvarVinculoCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await vinculoService.SalvarAsync(comando, cancellationToken)));

    [HttpPatch("{id:guid}/ativar")]
    public Task<IActionResult> Ativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await vinculoService.AtivarAsync(id, cancellationToken)));

    [HttpPatch("{id:guid}/inativar")]
    public Task<IActionResult> Inativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await vinculoService.InativarAsync(id, cancellationToken)));

    [HttpPost("lote")]
    public Task<IActionResult> VincularEmLote([FromBody] VincularEmLoteCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await vinculoService.VincularEmLoteAsync(comando, cancellationToken)));
}
