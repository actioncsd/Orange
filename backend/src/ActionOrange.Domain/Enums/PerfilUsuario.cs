namespace ActionOrange.Domain.Enums;

/// <summary>
/// Perfil de acesso do membro dentro de uma organização. O administrador da plataforma não é um perfil de
/// organização: é a flag <c>Usuario.EhAdminPlataforma</c>.
/// </summary>
public enum PerfilUsuario
{
    Administrador = 1,
    Gestor = 2,
    Colaborador = 3,
}
