using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Commands;

public sealed record EnviarConviteParceiroCommand(Guid ProjetoId, string Email);

public sealed record AceitarConviteParceiroCommand(
    string Token, string Nome, string Cpf, TipoContratoParceiro TipoContrato, string Senha, string ConfirmarSenha);
