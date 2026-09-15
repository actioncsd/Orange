using System.Security.Claims;
using ActionOrange.Application.Abstractions;
using ActionOrange.Domain.Enums;
using ActionOrange.Infrastructure.Adapters.Security;
using Microsoft.AspNetCore.Http;

namespace ActionOrange.Api.Adapters.Security;

public class HttpTenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid OrganizacaoId
    {
        get
        {
            var valor = User?.FindFirstValue(JwtTokenGenerator.ClaimOrganizacaoId);
            return Guid.TryParse(valor, out var id) ? id : Guid.Empty;
        }
    }

    public Guid? ParceiroId
    {
        get
        {
            var valor = User?.FindFirstValue(JwtTokenGenerator.ClaimParceiroId);
            return Guid.TryParse(valor, out var id) ? id : null;
        }
    }

    // Perfil do membro na organização ativa; nulo quando não há organização selecionada (ex.: admin da plataforma).
    public PerfilUsuario? Perfil
    {
        get
        {
            var perfis = User?.FindAll(ClaimTypes.Role).Select(c => c.Value) ?? [];

            foreach (var valor in perfis)
            {
                if (Enum.TryParse<PerfilUsuario>(valor, out var perfil) && Enum.IsDefined(perfil))
                    return perfil;
            }

            return null;
        }
    }

    public bool EhAdminGeral => User?.IsInRole(Papeis.AdminPlataforma) ?? false;
}
