using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/projetos")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize(Roles = Perfis.AdministradorOuGestor)]
public class ProjetosController(IProjetoService projetoService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ProjetosQuery query, CancellationToken cancellationToken)
        => Ok(await projetoService.SearchAsync(new BuscarProjetosQuery(query.ContaId, query.Busca, query.Ativo), cancellationToken));

    [HttpGet("{id:guid}")]
    public Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await projetoService.ObterAsync(id, cancellationToken)));

    [HttpPost]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Create([FromBody] CriarProjetoCommand comando, CancellationToken cancellationToken)
        => Executar(async () =>
        {
            var dto = await projetoService.CreateAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
        });

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Update(Guid id, [FromBody] AtualizarProjetoCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await projetoService.UpdateAsync(id, comando, cancellationToken)));

    [HttpPatch("{id:guid}/ativar")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Ativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await projetoService.AtivarAsync(id, cancellationToken)));

    [HttpPatch("{id:guid}/inativar")]
    [Authorize(Roles = Perfis.Administrador)]
    public Task<IActionResult> Inativar(Guid id, CancellationToken cancellationToken)
        => Executar(async () => Ok(await projetoService.InativarAsync(id, cancellationToken)));

    // Equipe do projeto: o serviço confere se o Gestor é o gerente responsável.
    [HttpGet("{projetoId:guid}/equipe")]
    public Task<IActionResult> GetEquipe(Guid projetoId, CancellationToken cancellationToken)
        => Executar(async () => Ok(await projetoService.ListarEquipeAsync(projetoId, cancellationToken)));

    [HttpGet("{projetoId:guid}/equipe/disponiveis")]
    public Task<IActionResult> GetDisponiveis(Guid projetoId, CancellationToken cancellationToken)
        => Executar(async () => Ok(await projetoService.ListarDisponiveisParaEquipeAsync(projetoId, cancellationToken)));

    [HttpPost("{projetoId:guid}/equipe")]
    public Task<IActionResult> AdicionarNaEquipe(Guid projetoId, [FromBody] AdicionarNaEquipeCommand comando, CancellationToken cancellationToken)
        => Executar(async () =>
        {
            var dto = await projetoService.AdicionarNaEquipeAsync(projetoId, comando, cancellationToken);
            return CreatedAtAction(nameof(GetEquipe), new { projetoId }, dto);
        });

    [HttpPut("{projetoId:guid}/equipe/{alocacaoId:guid}")]
    public Task<IActionResult> AtualizarAlocacao(
        Guid projetoId, Guid alocacaoId, [FromBody] AtualizarAlocacaoCommand comando, CancellationToken cancellationToken)
        => Executar(async () => Ok(await projetoService.AtualizarAlocacaoAsync(projetoId, alocacaoId, comando, cancellationToken)));

    [HttpPatch("{projetoId:guid}/equipe/{alocacaoId:guid}/ativar")]
    public Task<IActionResult> AtivarAlocacao(Guid projetoId, Guid alocacaoId, CancellationToken cancellationToken)
        => Executar(async () => Ok(await projetoService.AtivarAlocacaoAsync(projetoId, alocacaoId, cancellationToken)));

    [HttpPatch("{projetoId:guid}/equipe/{alocacaoId:guid}/inativar")]
    public Task<IActionResult> InativarAlocacao(Guid projetoId, Guid alocacaoId, CancellationToken cancellationToken)
        => Executar(async () => Ok(await projetoService.InativarAlocacaoAsync(projetoId, alocacaoId, cancellationToken)));
}
