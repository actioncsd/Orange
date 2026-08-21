namespace ActionOrange.Domain.ValueObjects;

public record EnderecoContato
{
    public string Nome { get; }
    public string RazaoSocial { get; }
    public string Endereco { get; }
    public string Bairro { get; }
    public string Cidade { get; }
    public Cep Cep { get; }
    public string Uf { get; }
    public Email Email { get; }
    public Telefone Telefone { get; }

    private EnderecoContato(
        string nome, string razaoSocial, string endereco, string bairro,
        string cidade, Cep cep, string uf, Email email, Telefone telefone)
    {
        Nome = nome;
        RazaoSocial = razaoSocial;
        Endereco = endereco;
        Bairro = bairro;
        Cidade = cidade;
        Cep = cep;
        Uf = uf;
        Email = email;
        Telefone = telefone;
    }

    public static EnderecoContato Create(
        string nome, string razaoSocial, string endereco, string bairro,
        string cidade, string cep, string uf, string email, string telefone)
        => new(nome, razaoSocial, endereco, bairro, cidade,
            Cep.Create(cep), uf.ToUpperInvariant(), Email.Create(email), Telefone.Create(telefone));

    public static EnderecoContato Restaurar(
        string nome, string razaoSocial, string endereco, string bairro,
        string cidade, Cep cep, string uf, Email email, Telefone telefone)
        => new(nome, razaoSocial, endereco, bairro, cidade, cep, uf, email, telefone);
}
