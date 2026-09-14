namespace ActionOrange.Application.DTOs;

public record UsuarioDto(Guid Id, Guid OrganizacaoId, Guid? ParceiroId, string Nome, string Email, string Perfil, bool Ativo);

public record LoginResultDto(string Token, DateTime ExpiraEm, UsuarioDto Usuario);

public record CadastroOrganizacaoResultDto(OrganizacaoDto Organizacao, UsuarioDto Administrador);
