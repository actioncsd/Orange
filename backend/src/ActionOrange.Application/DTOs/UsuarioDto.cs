using ActionOrange.Application.Abstractions;
using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.DTOs;

/// <summary>
/// Usuário no contexto de uma organização: <see cref="OrganizacaoId"/>, <see cref="ParceiroId"/>, <see cref="Perfil"/> e
/// <see cref="Ativo"/> vêm do vínculo (membro) com a organização; sem vínculo, refletem o administrador da plataforma.
/// </summary>
public record UsuarioDto(Guid Id, Guid? OrganizacaoId, Guid? ParceiroId, string Nome, string Email, string Perfil, bool Ativo)
{
    public static UsuarioDto De(Usuario usuario, Parceiro? membro) => new(
        usuario.Id,
        membro?.OrganizacaoId,
        membro?.Id,
        usuario.Nome,
        usuario.Email.Value,
        membro?.Perfil.ToString() ?? (usuario.EhAdminPlataforma ? Papeis.AdminPlataforma : string.Empty),
        usuario.Ativo && (membro?.Ativo ?? true));
}

public record LoginResultDto(string Token, DateTime ExpiraEm, UsuarioDto Usuario);

public record CadastroOrganizacaoResultDto(OrganizacaoDto Organizacao, UsuarioDto Administrador);
