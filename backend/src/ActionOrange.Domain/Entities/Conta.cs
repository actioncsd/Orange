using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;

namespace ActionOrange.Domain.Entities;

public class Conta
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Cnpj Cnpj { get; private set; } = null!;
    public string Nome { get; private set; } = string.Empty;
    public string RazaoSocial { get; private set; } = string.Empty;
    public string Endereco { get; private set; } = string.Empty;
    public string Bairro { get; private set; } = string.Empty;
    public string Cidade { get; private set; } = string.Empty;
    public Cep Cep { get; private set; } = null!;
    public string Uf { get; private set; } = string.Empty;
    public Email Email { get; private set; } = null!;
    public Telefone Telefone { get; private set; } = null!;
    public bool Ativo { get; private set; }

    private Conta() { }

    private Conta(
        Guid id, Guid organizacaoId, Cnpj cnpj, string nome, string razaoSocial, string endereco,
        string bairro, string cidade, Cep cep, string uf, Email email, Telefone telefone, bool ativo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        Cnpj = cnpj;
        Nome = nome;
        RazaoSocial = razaoSocial;
        Endereco = endereco;
        Bairro = bairro;
        Cidade = cidade;
        Cep = cep;
        Uf = uf;
        Email = email;
        Telefone = telefone;
        Ativo = ativo;
    }

    public static Conta Create(
        Guid organizacaoId, string cnpj, string nome, string razaoSocial, string endereco,
        string bairro, string cidade, string cep, string uf, string email, string telefone)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("A conta deve estar vinculada a uma organização.");

        ValidarCampos(nome, razaoSocial, endereco, bairro, cidade, uf);

        return new Conta(
            Guid.NewGuid(), organizacaoId, Cnpj.Create(cnpj), nome, razaoSocial, endereco,
            bairro, cidade, Cep.Create(cep), uf.ToUpperInvariant(), Email.Create(email), Telefone.Create(telefone), ativo: true);
    }

    public static Conta Restore(
        Guid id, Guid organizacaoId, Cnpj cnpj, string nome, string razaoSocial, string endereco,
        string bairro, string cidade, Cep cep, string uf, Email email, Telefone telefone, bool ativo)
        => new(id, organizacaoId, cnpj, nome, razaoSocial, endereco, bairro, cidade, cep, uf, email, telefone, ativo);

    public void Update(
        string nome, string razaoSocial, string endereco, string bairro,
        string cidade, string cep, string uf, string email, string telefone)
    {
        ValidarCampos(nome, razaoSocial, endereco, bairro, cidade, uf);

        Nome = nome;
        RazaoSocial = razaoSocial;
        Endereco = endereco;
        Bairro = bairro;
        Cidade = cidade;
        Cep = Cep.Create(cep);
        Uf = uf.ToUpperInvariant();
        Email = Email.Create(email);
        Telefone = Telefone.Create(telefone);
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;

    private static void ValidarCampos(string nome, string razaoSocial, string endereco, string bairro, string cidade, string uf)
    {
        ValidarCampoObrigatorio(nome, "Nome da Conta", 40);
        ValidarCampoObrigatorio(razaoSocial, "Razão Social", 40);
        ValidarCampoObrigatorio(endereco, "Endereço", 50);
        ValidarCampoObrigatorio(bairro, "Bairro", 20);
        ValidarCampoObrigatorio(cidade, "Cidade", 20);

        if (uf.Length != 2)
            throw new DomainException("UF deve conter 2 posições.");
    }

    private static void ValidarCampoObrigatorio(string valor, string nomeCampo, int tamanhoMaximo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new DomainException($"{nomeCampo} não pode ser vazio.");

        if (valor.Length > tamanhoMaximo)
            throw new DomainException($"{nomeCampo} não pode exceder {tamanhoMaximo} posições.");
    }
}
