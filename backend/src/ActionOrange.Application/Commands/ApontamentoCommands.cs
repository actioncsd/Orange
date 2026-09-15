namespace ActionOrange.Application.Commands;

/// <summary>Apontamento do próprio usuário: o parceiro é descoberto pelo servidor a partir da organização do projeto.</summary>
public sealed record RegistrarMeuApontamentoCommand(Guid ProjetoId, DateOnly DataApontamento, string DescricaoAtividade, decimal HorasAlocadas);

public sealed record CriarApontamentoCommand(Guid ParceiroId, DateOnly DataApontamento, Guid ProjetoId, string DescricaoAtividade, decimal HorasAlocadas);
