namespace ActionOrange.Application.Abstractions;

public static class Papeis
{
    /// <summary>
    /// Papel gravado na sessão de quem tem <c>Usuario.EhAdminPlataforma</c>. Não é um perfil de organização: só dá acesso
    /// ao backoffice da plataforma, nunca aos dados de um tenant.
    /// </summary>
    public const string AdminPlataforma = "AdminPlataforma";
}
