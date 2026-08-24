namespace ActionOrange.Application.Queries;

public sealed record ObterRelatorioProjetoQuery(Guid ProjetoId, DateOnly DataInicio, DateOnly DataFim, Guid? ParceiroId = null);
