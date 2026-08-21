namespace ActionOrange.Application.DTOs;

public record ContaDto(
    Guid Id, Guid OrganizacaoId, string Cnpj, string Nome, string RazaoSocial, string Endereco,
    string Bairro, string Cidade, string Cep, string Uf, string Email, string Telefone, bool Ativo);
