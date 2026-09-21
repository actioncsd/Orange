namespace ActionOrange.Application.DTOs;

/// <param name="PodeApontar">Falso para vínculos com função administrativa, que não apontam horas.</param>
public record MeuProjetoDto(
    Guid OrganizacaoId, string OrganizacaoNome, Guid ProjetoId, string CodigoProjeto, string ProjetoNome,
    int HorasPlanejadas, decimal HorasApontadas, bool PodeApontar);

public record MeuApontamentoDto(
    Guid Id, Guid OrganizacaoId, string OrganizacaoNome, Guid ProjetoId, string CodigoProjeto, string ProjetoNome,
    DateOnly DataApontamento, string DescricaoAtividade, decimal HorasAlocadas);

/// <summary>Resumo do dia por organização: a carga horária depende do contrato do usuário em cada uma.</summary>
public record ResumoDiaOrganizacaoDto(
    Guid OrganizacaoId, string OrganizacaoNome, decimal HorasTotais, int? HorasContratadas, bool Completo, string? Mensagem);
