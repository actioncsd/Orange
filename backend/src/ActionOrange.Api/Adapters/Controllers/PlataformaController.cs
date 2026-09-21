using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

/// <summary>Backoffice da plataforma. Não exige organização ativa: o admin da plataforma pode não pertencer a nenhuma.</summary>
[ApiController]
[Route("api/plataforma/organizacoes")]
[Authorize(Policy = PoliticasDeAcesso.AdminPlataforma)]
public class PlataformaController(IPlataformaService plataformaService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] OrganizacoesPlataformaQuery query, CancellationToken cancellationToken)
        => Ok(await plataformaService.ListarOrganizacoesAsync(new BuscarOrganizacoesPlataformaQuery(query.Busca, query.Ativo), cancellationToken));

    [HttpGet("{id:guid}")]
    public Task<IActionResult> Obter(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await plataformaService.ObterOrganizacaoAsync(id, cancellationToken)));

    [HttpPatch("{id:guid}/suspender")]
    public Task<IActionResult> Suspender(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await plataformaService.SuspenderAsync(id, cancellationToken)));

    [HttpPatch("{id:guid}/reativar")]
    public Task<IActionResult> Reativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await plataformaService.ReativarAsync(id, cancellationToken)));
}
