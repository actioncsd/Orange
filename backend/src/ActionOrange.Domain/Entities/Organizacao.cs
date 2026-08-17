using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;

namespace ActionOrange.Domain.Entities;

public class Organizacao
{
    public Guid Id { get; private set; }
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
    public decimal PercentualImposto { get; private set; }

    private Organizacao() { }

    private Organizacao(
        Guid id, Cnpj cnpj, string nome, string razaoSocial, string endereco, string bairro,
        string cidade, Cep cep, string uf, Email email, Telefone telefone, decimal percentualImposto)
    {
        Id = id;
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
        PercentualImposto = percentualImposto;
    }

    public static Organizacao Create(
        string cnpj, string nome, string razaoSocial, string endereco, string bairro,
        string cidade, string cep, string uf, string email, string telefone, decimal percentualImposto)
    {
        ValidarCampoObrigatorio(nome, "Nome", 40);
        ValidarCampoObrigatorio(razaoSocial, "Razão Social", 40);
        ValidarCampoObrigatorio(endereco, "Endereço", 50);
        ValidarCampoObrigatorio(bairro, "Bairro", 20);
        ValidarCampoObrigatorio(cidade, "Cidade", 20);

        if (uf.Length != 2)
            throw new DomainException("UF deve conter 2 posições.");

        if (percentualImposto is < 0 or > 100)
            throw new DomainException("Percentual de imposto deve estar entre 0 e 100.");

        return new Organizacao(
            Guid.NewGuid(), Cnpj.Create(cnpj), nome, razaoSocial, endereco, bairro,
            cidade, Cep.Create(cep), uf.ToUpperInvariant(), Email.Create(email), Telefone.Create(telefone), percentualImposto);
    }

    public void Update(
        string nome, string razaoSocial, string endereco, string bairro,
        string cidade, string cep, string uf, string email, string telefone, decimal percentualImposto)
    {
        ValidarCampoObrigatorio(nome, "Nome", 40);
        ValidarCampoObrigatorio(razaoSocial, "Razão Social", 40);
        ValidarCampoObrigatorio(endereco, "Endereço", 50);
        ValidarCampoObrigatorio(bairro, "Bairro", 20);
        ValidarCampoObrigatorio(cidade, "Cidade", 20);

        if (uf.Length != 2)
            throw new DomainException("UF deve conter 2 posições.");

        if (percentualImposto is < 0 or > 100)
            throw new DomainException("Percentual de imposto deve estar entre 0 e 100.");

        Nome = nome;
        RazaoSocial = razaoSocial;
        Endereco = endereco;
        Bairro = bairro;
        Cidade = cidade;
        Cep = Cep.Create(cep);
        Uf = uf.ToUpperInvariant();
        Email = Email.Create(email);
        Telefone = Telefone.Create(telefone);
        PercentualImposto = percentualImposto;
    }

    public static Organizacao Restore(
        Guid id, Cnpj cnpj, string nome, string razaoSocial, string endereco, string bairro,
        string cidade, Cep cep, string uf, Email email, Telefone telefone, decimal percentualImposto)
        => new(id, cnpj, nome, razaoSocial, endereco, bairro, cidade, cep, uf, email, telefone, percentualImposto);

    private static void ValidarCampoObrigatorio(string valor, string nomeCampo, int tamanhoMaximo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new DomainException($"{nomeCampo} não pode ser vazio.");

        if (valor.Length > tamanhoMaximo)
            throw new DomainException($"{nomeCampo} não pode exceder {tamanhoMaximo} posições.");
    }
}
