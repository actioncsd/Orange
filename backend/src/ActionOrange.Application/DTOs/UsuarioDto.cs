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

public record OrganizacaoDaSessaoDto(Guid Id, string Nome, string Perfil);

/// <summary>
/// Sessão autenticada: <see cref="Usuario"/> reflete a organização ativa e <see cref="Organizacoes"/> lista todas as
/// organizações em que o usuário tem vínculo ativo (para o seletor de organização).
/// </summary>
public record SessaoDto(UsuarioDto Usuario, bool EhAdminPlataforma, IReadOnlyList<OrganizacaoDaSessaoDto> Organizacoes)
{
    public static SessaoDto De(
        Usuario usuario, Parceiro? membroAtivo, IEnumerable<Parceiro> vinculos, IEnumerable<Organizacao> organizacoes)
    {
        var nomes = organizacoes.ToDictionary(o => o.Id, o => o.Nome);

        var organizacoesDaSessao = vinculos
            .Where(v => nomes.ContainsKey(v.OrganizacaoId))
            .Select(v => new OrganizacaoDaSessaoDto(v.OrganizacaoId, nomes[v.OrganizacaoId], v.Perfil.ToString()))
            .OrderBy(o => o.Nome, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new SessaoDto(UsuarioDto.De(usuario, membroAtivo), usuario.EhAdminPlataforma, organizacoesDaSessao);
    }
}

public record CadastroOrganizacaoResultDto(OrganizacaoDto Organizacao, UsuarioDto Administrador);
