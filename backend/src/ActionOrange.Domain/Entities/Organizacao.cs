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
    public bool Ativo { get; private set; } = true;

    private Organizacao() { }

    private Organizacao(Guid id, Cnpj cnpj, EnderecoContato dados, decimal percentualImposto)
    {
        Id = id;
        Cnpj = cnpj;
        Nome = dados.Nome;
        RazaoSocial = dados.RazaoSocial;
        Endereco = dados.Endereco;
        Bairro = dados.Bairro;
        Cidade = dados.Cidade;
        Cep = dados.Cep;
        Uf = dados.Uf;
        Email = dados.Email;
        Telefone = dados.Telefone;
        PercentualImposto = percentualImposto;
    }

    public static Organizacao Create(string cnpj, EnderecoContato dados, decimal percentualImposto)
        => new(Guid.NewGuid(), Cnpj.Create(cnpj), dados, percentualImposto);

    public void Update(EnderecoContato dados, decimal percentualImposto)
    {
        Nome = dados.Nome;
        RazaoSocial = dados.RazaoSocial;
        Endereco = dados.Endereco;
        Bairro = dados.Bairro;
        Cidade = dados.Cidade;
        Cep = dados.Cep;
        Uf = dados.Uf;
        Email = dados.Email;
        Telefone = dados.Telefone;
        PercentualImposto = percentualImposto;
    }

    public static Organizacao Restore(Guid id, Cnpj cnpj, EnderecoContato dados, decimal percentualImposto, bool ativo = true)
        => new(id, cnpj, dados, percentualImposto) { Ativo = ativo };

    /// <summary>Suspende o acesso de todos os membros à organização (gestão da plataforma).</summary>
    public void Suspender() => Ativo = false;

    public void Reativar() => Ativo = true;
}
