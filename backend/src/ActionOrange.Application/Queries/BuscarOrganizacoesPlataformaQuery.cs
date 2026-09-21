namespace ActionOrange.Application.Queries;

/// <param name="Ativo">Verdadeiro para ativas, falso para suspensas, nulo para todas.</param>
public sealed record BuscarOrganizacoesPlataformaQuery(string? Busca, bool? Ativo);
