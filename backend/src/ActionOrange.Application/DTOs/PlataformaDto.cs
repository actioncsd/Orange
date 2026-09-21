namespace ActionOrange.Application.DTOs;

/// <param name="UltimoApontamento">Data do apontamento mais recente na organização: indica se o tenant está em uso.</param>
public record OrganizacaoPlataformaDto(
    Guid Id, string Nome, string RazaoSocial, string Cnpj, string Email, string Telefone, string Cidade, string Uf, bool Ativo,
    int MembrosAtivos, int AdministradoresAtivos, int ProjetosAtivos, DateOnly? UltimoApontamento);

/// <summary>Detalhe da organização no backoffice, com os administradores para contato.</summary>
public record OrganizacaoPlataformaDetalheDto(OrganizacaoPlataformaDto Organizacao, IReadOnlyList<AdministradorOrganizacaoDto> Administradores);

public record AdministradorOrganizacaoDto(string Nome, string Email, bool Ativo);
