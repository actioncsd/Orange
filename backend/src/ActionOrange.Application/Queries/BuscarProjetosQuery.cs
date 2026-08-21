namespace ActionOrange.Application.Queries;

public sealed record BuscarProjetosQuery(Guid? ContaId, string? Busca, bool? Ativo);
