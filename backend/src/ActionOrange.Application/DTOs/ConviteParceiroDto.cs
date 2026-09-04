namespace ActionOrange.Application.DTOs;

public record ConviteParceiroDto(
    Guid Id, Guid ProjetoId, string ProjetoNome, string CodigoProjeto, string Email,
    string Status, DateTime DataEnvio, DateTime DataExpiracao);

public record ValidarConviteDto(string Email, Guid ProjetoId, string ProjetoNome, string CodigoProjeto, DateTime DataExpiracao);
