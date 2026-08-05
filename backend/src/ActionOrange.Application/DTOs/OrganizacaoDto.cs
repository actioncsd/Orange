namespace ActionOrange.Application.DTOs;

public record OrganizacaoDto(
    Guid Id, string Cnpj, string Nome, string RazaoSocial, string Endereco, string Bairro,
    string Cidade, string Cep, string Uf, string Email, string Telefone, decimal PercentualImposto);
