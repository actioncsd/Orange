using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/relatorios")]
[Authorize]
public class RelatoriosController(IRelatorioService relatorioService) : ControllerBase
{
    [HttpGet("projeto")]
    [Authorize(Roles = "AdminGeral,Administrador")]
    public async Task<IActionResult> GetRelatorioProjeto(
        [FromQuery] Guid projetoId, [FromQuery] DateOnly? dataInicio, [FromQuery] DateOnly? dataFim,
        [FromQuery] Guid? consultorId, CancellationToken cancellationToken)
    {
        var fim = dataFim ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var inicio = dataInicio ?? fim.AddDays(-29);

        try
        {
            return Ok(await relatorioService.ObterRelatorioProjetoAsync(projetoId, inicio, fim, consultorId, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpGet("parceiro")]
    [Authorize(Roles = "AdminGeral,Administrador,Gestor,Colaborador")]
    public async Task<IActionResult> GetRelatorioParceiro(
        [FromQuery] Guid? parceiroId, [FromQuery] DateOnly? dataInicio, [FromQuery] DateOnly? dataFim,
        [FromQuery] Guid? projetoId, CancellationToken cancellationToken)
    {
        // Gestor/Colaborador (universo "Parceiro") sempre consultam o próprio relatório — o
        // parceiroId do token sobrescreve qualquer valor enviado no request.
        var id = User.EhParceiro() ? User.ParceiroId() : parceiroId;
        if (id is null)
            return BadRequest(new { error = "Informe o parceiro para consultar o relatório." });

        var fim = dataFim ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var inicio = dataInicio ?? fim.AddDays(-29);

        try
        {
            return Ok(await relatorioService.ObterRelatorioParceiroAsync(id.Value, inicio, fim, projetoId, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
