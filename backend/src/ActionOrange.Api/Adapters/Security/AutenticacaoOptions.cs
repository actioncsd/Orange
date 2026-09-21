namespace ActionOrange.Api.Adapters.Security;

public class AutenticacaoOptions
{
    public const string Secao = "Autenticacao";
    public const string NomeCookieSessao = "orange.sid";
    public const string NomeCookieAntiforgery = "orange.csrf";
    public const string CabecalhoCsrf = "X-XSRF-TOKEN";

    public int DuracaoSessaoHoras { get; set; } = 8;

    /// <summary>
    /// "Lax" exige front e API no mesmo site (ex.: app.dominio.com.br e api.dominio.com.br, ou proxy /api).
    /// "None" só para front e API em sites diferentes — navegadores que bloqueiam cookies de terceiros derrubam a sessão.
    /// </summary>
    public SameSiteMode CookieSameSite { get; set; } = SameSiteMode.Lax;

    /// <summary>Por quanto tempo uma sessão validada contra o banco fica em cache (0 = valida a cada requisição).</summary>
    public int CacheValidacaoSessaoSegundos { get; set; } = 60;

    /// <summary>Tentativas por minuto, por IP, em login, cadastro e aceite de convite.</summary>
    public int TentativasPorMinuto { get; set; } = 10;
}
