using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;

namespace ActionOrange.Domain.Entities;

public class Conta : ITenantEntity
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

    private Conta(Guid id, Guid organizacaoId, Cnpj cnpj, EnderecoContato dados, bool ativo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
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
        Ativo = ativo;
    }

    public static Conta Create(Guid organizacaoId, string cnpj, EnderecoContato dados)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("A conta deve estar vinculada a uma organização.");

        return new Conta(Guid.NewGuid(), organizacaoId, Cnpj.Create(cnpj), dados, ativo: true);
    }

    public static Conta Restore(Guid id, Guid organizacaoId, Cnpj cnpj, EnderecoContato dados, bool ativo)
        => new(id, organizacaoId, cnpj, dados, ativo);

    public void Update(EnderecoContato dados)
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
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;
}
