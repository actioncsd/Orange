using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Commands;

/// <summary>
/// Quem convida define todas as condições. Com <see cref="ProjetoId"/>, o convidado já entra alocado no projeto;
/// com <see cref="ParceiroExistenteId"/>, assume um parceiro legado sem acesso (mantendo o histórico).
/// </summary>
public sealed record EnviarConviteCommand(
    string Email,
    PerfilUsuario Perfil,
    FuncaoParceiro Funcao,
    TipoContratoParceiro TipoContrato,
    decimal CustoHora,
    Guid? ProjetoId = null,
    int? HorasPlanejadas = null,
    decimal? CustoHoraEspecifico = null,
    Guid? ParceiroExistenteId = null);

public sealed record AceitarConviteComNovaContaCommand(string Nome, string Cpf, string Senha, string ConfirmarSenha);

public sealed record AceitarConviteComContaExistenteCommand(string Senha);
