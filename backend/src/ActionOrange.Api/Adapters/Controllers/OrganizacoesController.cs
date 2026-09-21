using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

/// <summary>Organização do próprio usuário. A lista de todas as organizações fica no backoffice (<c>/api/plataforma</c>).</summary>
[ApiController]
[Route("api/organizacoes")]
public class OrganizacoesController(IOrganizacaoService organizacaoService) : ApiControllerBase
{
    [HttpGet("atual")]
    [Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
    [Authorize(Roles = Perfis.Todos)]
    public async Task<IActionResult> GetAtual(CancellationToken cancellationToken)
        => Ok(await organizacaoService.GetAtualAsync(cancellationToken));

    // Qualquer usuário autenticado pode abrir uma nova organização (e vira Administrador dela).
    [HttpPost]
    [Authorize]
    public Task<IActionResult> Create([FromBody] CriarOrganizacaoCommand comando, CancellationToken cancellationToken)
        => Executar(async () => StatusCode(StatusCodes.Status201Created, await organizacaoService.CreateAsync(comando, cancellationToken)));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Update(Guid id, [FromBody] AtualizarOrganizacaoCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await organizacaoService.UpdateAsync(id, comando, cancellationToken)));
}
