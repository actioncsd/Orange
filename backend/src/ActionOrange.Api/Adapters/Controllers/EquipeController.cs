using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AppQueries = ActionOrange.Application.Queries;

namespace ActionOrange.Api.Adapters.Controllers;

/// <summary>Equipe da organização ativa. Novas pessoas entram somente por convite (<c>/api/convites</c>).</summary>
[ApiController]
[Route("api/equipe")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize(Roles = Perfis.Administrador)]
public class EquipeController(IEquipeService equipeService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] BuscaAtivoQuery query, CancellationToken cancellationToken)
        => Ok(await equipeService.ListarAsync(new AppQueries.BuscaAtivoQuery(query.Busca, query.Ativo), cancellationToken));

    [HttpPut("{id:guid}")]
    public Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarMembroCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await equipeService.AtualizarAsync(id, comando, cancellationToken)));

    [HttpPatch("{id:guid}/ativar")]
    public Task<IActionResult> Ativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await equipeService.AtivarAsync(id, cancellationToken)));

    [HttpPatch("{id:guid}/inativar")]
    public Task<IActionResult> Inativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await equipeService.InativarAsync(id, cancellationToken)));
}
