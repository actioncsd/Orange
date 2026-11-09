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
    public Cep? Cep { get; private set; }
    public string Uf { get; private set; } = string.Empty;
    public Email Email { get; private set; } = null!;
    public Telefone? Telefone { get; private set; }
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

    public static Organizacao CriarSimplificada(string cnpj, string nome, string email)
    {
        var organizacao = new Organizacao { Id = Guid.NewGuid(), Cnpj = Cnpj.Create(cnpj) };

        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("Nome da organização é obrigatório.");

        organizacao.Nome = nome.Trim();
        organizacao.RazaoSocial = organizacao.Nome;
        organizacao.Email = Email.Create(email);
        organizacao.PercentualImposto = 0m;

        return organizacao;
    }

    public void PreencherDadosOpcionais(
        string? razaoSocial, string? endereco, string? bairro, string? cidade, string? cep, string? uf,
        string? email, string? telefone, decimal? percentualImposto)
    {
        if (!string.IsNullOrWhiteSpace(razaoSocial)) RazaoSocial = razaoSocial.Trim();
        if (!string.IsNullOrWhiteSpace(endereco)) Endereco = endereco.Trim();
        if (!string.IsNullOrWhiteSpace(bairro)) Bairro = bairro.Trim();
        if (!string.IsNullOrWhiteSpace(cidade)) Cidade = cidade.Trim();
        if (!string.IsNullOrWhiteSpace(cep)) Cep = ValueObjects.Cep.Create(cep);
        if (!string.IsNullOrWhiteSpace(uf)) Uf = uf.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(email)) Email = ValueObjects.Email.Create(email);
        if (!string.IsNullOrWhiteSpace(telefone)) Telefone = ValueObjects.Telefone.Create(telefone);

        if (percentualImposto is { } percentual)
        {
            if (percentual is < 0 or > 100)
                throw new DomainException("Percentual de imposto deve estar entre 0 e 100.");

            PercentualImposto = percentual;
        }
    }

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
