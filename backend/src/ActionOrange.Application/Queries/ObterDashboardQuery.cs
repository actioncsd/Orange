namespace ActionOrange.Application.Queries;

public sealed record ObterDashboardQuery(DateOnly DataInicio, DateOnly DataFim, Guid? ProjetoId = null, Guid? ParceiroId = null);
