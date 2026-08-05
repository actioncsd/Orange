namespace ActionOrange.Application.Commands;

public sealed record CriarApontamentoCommand(Guid ParceiroId, DateOnly DataApontamento, Guid ProjetoId, string DescricaoAtividade, decimal HorasAlocadas);
