using System.Security.Claims;
using ActionOrange.Application.Abstractions;
using ActionOrange.Domain.Enums;
using ActionOrange.Infrastructure.Adapters.Security;
using Microsoft.AspNetCore.Http;

namespace ActionOrange.Api.Adapters.Security;

/// <summary>
/// Resolve o tenant a partir do usuário autenticado da requisição HTTP atual.
/// Fora de um request autenticado (migrations de design-time, endpoints anônimos), retorna
/// valores "vazios" — nunca lança, e nunca concede acesso por omissão.
/// </summary>
public class HttpTenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    private System.Security.Claims.ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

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

    public PerfilUsuario Perfil
    {
        get
        {
            var valor = User?.FindFirstValue(System.Security.Claims.ClaimTypes.Role);
            return Enum.TryParse<PerfilUsuario>(valor, out var perfil) ? perfil : PerfilUsuario.Colaborador;
        }
    }

    public bool EhAdminGeral => Perfil == PerfilUsuario.AdminGeral;
}
