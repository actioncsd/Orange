namespace ActionOrange.Application.Queries;

public sealed record ObterRelatorioParceiroQuery(Guid ParceiroId, DateOnly DataInicio, DateOnly DataFim, Guid? ProjetoId = null);
