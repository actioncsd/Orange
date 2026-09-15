namespace ActionOrange.Application.Queries;

/// <summary>Sem datas, considera os últimos 30 dias.</summary>
public sealed record ListarMeusApontamentosQuery(DateOnly? DataInicio, DateOnly? DataFim);
