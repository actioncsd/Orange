namespace ActionOrange.Api.Adapters.Security;

public class AutenticacaoOptions
{
    public const string Secao = "Autenticacao";
    public const string NomeCookieSessao = "orange.sid";
    public const string NomeCookieAntiforgery = "orange.csrf";
    public const string CabecalhoCsrf = "X-XSRF-TOKEN";

    public int DuracaoSessaoHoras { get; set; } = 8;

    /// <summary>
    /// "Lax" (padrão) exige front e API no mesmo site (ex.: app.dominio.com.br e api.dominio.com.br, ou proxy /api).
    /// <para>
    /// "None" é para front e API em sites diferentes: o cookie passa a sair com Secure e Partitioned em qualquer
    /// ambiente. O Safari e outros navegadores que bloqueiam cookies de terceiros continuam descartando a sessão,
    /// então é uma solução temporária. A proteção contra CSRF não depende disto: continua no token antiforgery.
    /// </para>
    /// </summary>
    public SameSiteMode CookieSameSite { get; set; } = SameSiteMode.None;

    /// <summary>Por quanto tempo uma sessão validada contra o banco fica em cache (0 = valida a cada requisição).</summary>
    public int CacheValidacaoSessaoSegundos { get; set; } = 60;

    /// <summary>Tentativas por minuto, por IP, em login, cadastro e aceite de convite.</summary>
    public int TentativasPorMinuto { get; set; } = 10;
}
