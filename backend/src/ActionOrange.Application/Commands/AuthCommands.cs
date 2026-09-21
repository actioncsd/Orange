namespace ActionOrange.Application.Commands;

public sealed record CriarOrganizacaoCommand(
    string Cnpj, string Nome, string RazaoSocial, string Endereco, string Bairro,
    string Cidade, string Cep, string Uf, string Email, string Telefone, decimal PercentualImposto);

public sealed record AtualizarOrganizacaoCommand(
    string Nome, string RazaoSocial, string Endereco, string Bairro,
    string Cidade, string Cep, string Uf, string Email, string Telefone, decimal PercentualImposto);

public sealed record LoginCommand(string Email, string Senha);

public sealed record TrocarOrganizacaoCommand(Guid OrganizacaoId);

public sealed record CadastrarOrganizacaoCommand(
    string Cnpj, string Nome, string RazaoSocial, string Endereco, string Bairro,
    string Cidade, string Cep, string Uf, string Email, string Telefone, decimal PercentualImposto,
    string NomeAdministrador, string EmailAdministrador, string Senha);
