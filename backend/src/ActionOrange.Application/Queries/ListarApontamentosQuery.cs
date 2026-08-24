namespace ActionOrange.Application.Queries;

public sealed record ListarApontamentosQuery(Guid? ParceiroId, Guid? ProjetoId, DateOnly? DataInicio, DateOnly? DataFim);
