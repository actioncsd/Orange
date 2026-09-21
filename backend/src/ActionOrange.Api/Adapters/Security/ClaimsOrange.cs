using System.Security.Claims;
using ActionOrange.Domain.Enums;

namespace ActionOrange.Api.Adapters.Security;

/// <summary>Claims gravadas no cookie de sessão e a leitura tipada delas.</summary>
public static class ClaimsOrange
{
    public const string UsuarioId = "sub";
    public const string Email = "email";
    public const string SecurityStamp = "securityStamp";
    public const string OrganizacaoId = "organizacaoId";
    public const string ParceiroId = "parceiroId";

    public static Guid? LerGuid(this ClaimsPrincipal? principal, string tipo)
        => Guid.TryParse(principal?.FindFirstValue(tipo), out var valor) ? valor : null;

    /// <summary>Perfil do membro na organização ativa (o papel de admin da plataforma não é um perfil de organização).</summary>
    public static PerfilUsuario? LerPerfil(this ClaimsPrincipal? principal)
    {
        var papeis = principal?.FindAll(ClaimTypes.Role).Select(c => c.Value) ?? [];

        foreach (var papel in papeis)
        {
            if (Enum.TryParse<PerfilUsuario>(papel, out var perfil) && Enum.IsDefined(perfil))
                return perfil;
        }

        return null;
    }
}
