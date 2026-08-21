using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IDashboardService
{
    Task<DashboardDto> ObterAsync(ObterDashboardQuery query, CancellationToken cancellationToken = default);
}
