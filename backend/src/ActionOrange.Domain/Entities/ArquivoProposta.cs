using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.Entities;

public class ArquivoProposta : ITenantEntity
{
    public const int TamanhoMaximoBytes = 10 * 1024 * 1024;
    public const int TamanhoMaximoNome = 200;

    public static readonly IReadOnlyDictionary<string, string> TiposPermitidos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    };

    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Guid ProjetoId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long Tamanho { get; private set; }
    public byte[] Conteudo { get; private set; } = [];

    private ArquivoProposta() { }

    private ArquivoProposta(Guid id, Guid organizacaoId, Guid projetoId, string nome, string contentType, byte[] conteudo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        ProjetoId = projetoId;
        Nome = nome;
        ContentType = contentType;
        Tamanho = conteudo.LongLength;
        Conteudo = conteudo;
    }

    public static ArquivoProposta Create(Guid organizacaoId, Guid projetoId, string nome, byte[] conteudo)
    {
        if (organizacaoId == Guid.Empty || projetoId == Guid.Empty)
            throw new DomainException("O arquivo deve estar vinculado a um projeto.");

        var (nomeValido, contentType) = Validar(nome, conteudo);

        return new ArquivoProposta(Guid.NewGuid(), organizacaoId, projetoId, nomeValido, contentType, conteudo);
    }

    public void Substituir(string nome, byte[] conteudo)
    {
        var (nomeValido, contentType) = Validar(nome, conteudo);

        Nome = nomeValido;
        ContentType = contentType;
        Tamanho = conteudo.LongLength;
        Conteudo = conteudo;
    }

    private static (string Nome, string ContentType) Validar(string nome, byte[] conteudo)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new CampoInvalidoException("Arquivo", "Nome do arquivo é obrigatório.");

        // No Linux "\" não é separador: normaliza para o caminho do Windows também ser removido.
        var nomeLimpo = Path.GetFileName(nome.Trim().Replace('\\', '/'));

        if (nomeLimpo.Length > TamanhoMaximoNome)
            throw new CampoInvalidoException("Arquivo", $"Nome do arquivo deve ter no máximo {TamanhoMaximoNome} caracteres.");

        if (!TiposPermitidos.TryGetValue(Path.GetExtension(nomeLimpo), out var contentType))
            throw new CampoInvalidoException("Arquivo", "Formato não aceito. Envie PDF, DOC, DOCX, XLS ou XLSX.");

        if (conteudo.Length == 0)
            throw new CampoInvalidoException("Arquivo", "O arquivo está vazio.");

        if (conteudo.Length > TamanhoMaximoBytes)
            throw new CampoInvalidoException("Arquivo", "O arquivo deve ter no máximo 10 MB.");

        return (nomeLimpo, contentType);
    }
}
