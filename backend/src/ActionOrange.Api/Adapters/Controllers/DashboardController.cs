using ActionOrange.Api.Adapters.Controllers.Requests;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = PoliticasDeAcesso.RequerOrganizacao)]
[Authorize(Roles = "AdminGeral,Administrador,Gestor,Colaborador")]
public class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] DashboardQuery query, CancellationToken cancellationToken)
    {
        var fim = query.DataFim ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var inicio = query.DataInicio ?? fim.AddDays(-29);

        var consulta = new ObterDashboardQuery(inicio, fim, query.ProjetoId, query.ParceiroId);
        return Ok(await dashboardService.ObterAsync(consulta, cancellationToken));
    }
}
