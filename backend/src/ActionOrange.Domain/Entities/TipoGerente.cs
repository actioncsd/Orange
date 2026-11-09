using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.Entities;

public class TipoGerente : ITenantEntity
{
    public const int TamanhoMaximoNome = 40;

    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public bool Ativo { get; private set; }

    private TipoGerente() { }

    private TipoGerente(Guid id, Guid organizacaoId, string nome, bool ativo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        Nome = nome;
        Ativo = ativo;
    }

    public static TipoGerente Create(Guid organizacaoId, string nome)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O tipo de gerente deve estar vinculado a uma organização.");

        return new TipoGerente(Guid.NewGuid(), organizacaoId, NomeValido(nome), ativo: true);
    }

    public static TipoGerente Restore(Guid id, Guid organizacaoId, string nome, bool ativo)
        => new(id, organizacaoId, nome, ativo);

    public void Renomear(string nome) => Nome = NomeValido(nome);

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;

    private static string NomeValido(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new CampoInvalidoException("Nome", "Nome é obrigatório.");

        var valor = nome.Trim();

        if (valor.Length > TamanhoMaximoNome)
            throw new CampoInvalidoException("Nome", $"Nome deve ter no máximo {TamanhoMaximoNome} caracteres.");

        return valor;
    }
}
