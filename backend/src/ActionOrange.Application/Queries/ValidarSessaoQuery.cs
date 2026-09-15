using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Queries;

/// <summary>Dados gravados na sessão (cookie), revalidados contra o banco durante a vida da sessão.</summary>
public sealed record ValidarSessaoQuery(Guid UsuarioId, Guid SecurityStamp, Guid? OrganizacaoId, Guid? ParceiroId, PerfilUsuario? Perfil);
