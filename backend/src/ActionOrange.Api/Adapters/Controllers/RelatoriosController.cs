using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/relatorios")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize]
public class RelatoriosController(IRelatorioService relatorioService) : ControllerBase
{
    [HttpGet("projeto")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> GetRelatorioProjeto([FromQuery] RelatorioProjetoQuery query, CancellationToken cancellationToken)
    {
        var fim = query.DataFim ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var inicio = query.DataInicio ?? fim.AddDays(-29);

        try
        {
            var consulta = new ObterRelatorioProjetoQuery(query.ProjetoId, inicio, fim, query.ConsultorId);
            return Ok(await relatorioService.ObterRelatorioProjetoAsync(consulta, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpGet("parceiro")]
    [Authorize(Roles = "AdminGeral,Administrador,Gestor,Colaborador")]
    public async Task<IActionResult> GetRelatorioParceiro([FromQuery] RelatorioParceiroQuery query, CancellationToken cancellationToken)
    {
        var id = User.EhParceiro() ? User.ParceiroId() : query.ParceiroId;
        if (id is null)
            return BadRequest(new { error = "Informe o parceiro para consultar o relatório." });

        var fim = query.DataFim ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var inicio = query.DataInicio ?? fim.AddDays(-29);

        try
        {
            var consulta = new ObterRelatorioParceiroQuery(id.Value, inicio, fim, query.ProjetoId);
            return Ok(await relatorioService.ObterRelatorioParceiroAsync(consulta, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
