using System.Security.Claims;
using ActionOrange.Application.Abstractions;
using ActionOrange.Domain.Enums;

namespace ActionOrange.Api.Adapters.Security;

public class HttpTenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid? UsuarioId => User.LerGuid(ClaimsOrange.UsuarioId);

    public Guid OrganizacaoId => User.LerGuid(ClaimsOrange.OrganizacaoId) ?? Guid.Empty;

    public Guid? ParceiroId => User.LerGuid(ClaimsOrange.ParceiroId);

    // Perfil do membro na organização ativa; nulo quando não há organização selecionada (ex.: admin da plataforma).
    public PerfilUsuario? Perfil => User.LerPerfil();

    public bool EhAdminPlataforma => User?.IsInRole(Papeis.AdminPlataforma) ?? false;
}
