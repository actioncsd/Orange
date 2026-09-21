namespace ActionOrange.Application.DTOs;

/// <param name="Status">Pendente, Expirado, Aceito ou Cancelado.</param>
public record ConviteDto(
    Guid Id, string Email, string Perfil, string Funcao, string TipoContrato, decimal CustoHora,
    Guid? ProjetoId, string? ProjetoNome, string? CodigoProjeto, int? HorasPlanejadas, decimal? CustoHoraEspecifico,
    string Status, DateTime DataEnvio, DateTime DataExpiracao);

/// <param name="AlocadoDiretamente">O e-mail já era membro ativo: foi alocado no projeto sem precisar de convite.</param>
public record ResultadoEnvioConviteDto(bool AlocadoDiretamente, string Mensagem, ConviteDto? Convite);

/// <summary>O que o convidado vê antes de aceitar. <see cref="ContaExistente"/> decide entre criar conta ou confirmar a senha.</summary>
public record ConviteParaAceiteDto(
    string Email, string OrganizacaoNome, Guid? ProjetoId, string? ProjetoNome, string? CodigoProjeto,
    string Perfil, string Funcao, string TipoContrato, DateTime DataExpiracao, bool ContaExistente);
