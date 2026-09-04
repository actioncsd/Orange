namespace ActionOrange.Application.Abstractions;

public class ConviteParceiroOptions
{
    public const string SectionName = "ConviteParceiro";

    public int ValidadeHoras { get; set; } = 48;

    public string UrlCadastro { get; set; } = string.Empty;
}
