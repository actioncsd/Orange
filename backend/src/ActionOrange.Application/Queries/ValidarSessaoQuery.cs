using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Queries;

/// <summary>Dados gravados na sessão (cookie), revalidados contra o banco durante a vida da sessão.</summary>
/// <param name="EhAdminPlataforma">A sessão foi aberta com acesso ao backoffice da plataforma.</param>
public sealed record ValidarSessaoQuery(
    Guid UsuarioId, Guid SecurityStamp, Guid? OrganizacaoId, Guid? ParceiroId, PerfilUsuario? Perfil, bool EhAdminPlataforma = false);
