namespace ActionOrange.Application.Commands;

public sealed record CriarContaCommand(
    string Cnpj, string Nome, string RazaoSocial, string Endereco,
    string Bairro, string Cidade, string Cep, string Uf, string Email, string Telefone);

public sealed record AtualizarContaCommand(
    string Nome, string RazaoSocial, string Endereco,
    string Bairro, string Cidade, string Cep, string Uf, string Email, string Telefone);
