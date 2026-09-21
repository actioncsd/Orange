using ActionOrange.Domain.Enums;

namespace ActionOrange.Api.Adapters.Security;

/// <summary>
/// Papéis aceitos nos endpoints de gestão da organização. O papel de administrador da plataforma fica de fora de
/// propósito: ele não é um perfil de organização e não pode somar permissões ao vínculo que a pessoa tem no tenant.
/// </summary>
public static class Perfis
{
    public const string Administrador = nameof(PerfilUsuario.Administrador);
    public const string AdministradorOuGestor = nameof(PerfilUsuario.Administrador) + "," + nameof(PerfilUsuario.Gestor);
    public const string Todos = nameof(PerfilUsuario.Administrador) + "," + nameof(PerfilUsuario.Gestor) + "," + nameof(PerfilUsuario.Colaborador);
}
