using ActionOrange.Application.Ports.Inbound;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "AdminGeral,Administrador,Gestor,Colaborador")]
public class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] DateOnly? dataInicio, [FromQuery] DateOnly? dataFim,
        [FromQuery] Guid? projetoId, [FromQuery] Guid? parceiroId, CancellationToken cancellationToken)
    {
        var fim = dataFim ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var inicio = dataInicio ?? fim.AddDays(-29);

        return Ok(await dashboardService.ObterAsync(inicio, fim, projetoId, parceiroId, cancellationToken));
    }
}
