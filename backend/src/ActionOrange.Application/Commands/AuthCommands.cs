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
    string Cnpj, string Nome, string NomeAdministrador, string EmailAdministrador, string Senha,
    string? RazaoSocial = null, string? Endereco = null, string? Bairro = null, string? Cidade = null, string? Cep = null,
    string? Uf = null, string? Email = null, string? Telefone = null, decimal? PercentualImposto = null);
