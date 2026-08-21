using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Commands;

public sealed record CriarUsuarioCommand(Guid? ParceiroId, string Nome, string Email, string Senha, PerfilUsuario Perfil);

public sealed record AtualizarUsuarioCommand(Guid? ParceiroId, string Nome, PerfilUsuario Perfil);
