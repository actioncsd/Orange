namespace ActionOrange.Api.Adapters.Security;

public static class PoliticasDeAcesso
{
    /// <summary>Sessão com organização selecionada: exigida pelos endpoints de dados de tenant.</summary>
    public const string RequerOrganizacao = "RequerOrganizacao";

    /// <summary>Backoffice da plataforma: só quem tem <c>Usuario.EhAdminPlataforma</c>, com ou sem organização ativa.</summary>
    public const string AdminPlataforma = "AdminPlataforma";

    /// <summary>Limite de tentativas dos endpoints anônimos que recebem credenciais.</summary>
    public const string LimiteAutenticacao = "LimiteAutenticacao";
}
