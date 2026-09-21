namespace ActionOrange.Application.Queries;

/// <param name="ParceiroId">Usado só pelo Administrador; os demais perfis sempre consultam o próprio relatório.</param>
public sealed record ObterRelatorioParceiroQuery(Guid? ParceiroId, DateOnly DataInicio, DateOnly DataFim, Guid? ProjetoId = null);
