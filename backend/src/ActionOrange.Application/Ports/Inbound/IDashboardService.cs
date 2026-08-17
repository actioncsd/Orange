using ActionOrange.Application.DTOs;

namespace ActionOrange.Application.Ports.Inbound;

public interface IDashboardService
{
    Task<DashboardDto> ObterAsync(DateOnly dataInicio, DateOnly dataFim, Guid? projetoId = null, Guid? parceiroId = null, CancellationToken cancellationToken = default);
}
