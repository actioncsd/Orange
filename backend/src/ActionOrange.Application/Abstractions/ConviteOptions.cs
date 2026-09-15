namespace ActionOrange.Application.Abstractions;

public class ConviteOptions
{
    // Mantém o nome da seção já usado nas variáveis de ambiente dos deploys (ConviteParceiro__UrlCadastro).
    public const string SectionName = "ConviteParceiro";

    public int ValidadeHoras { get; set; } = 48;

    /// <summary>Página do front que recebe o token (ex.: https://app.dominio.com.br/convite).</summary>
    public string UrlCadastro { get; set; } = string.Empty;
}
