using System.Security.Claims;
using ActionOrange.Domain.Enums;

namespace ActionOrange.Api.Adapters.Security;

public static class ClaimsPrincipalExtensions
{
    public static Guid? ParceiroId(this ClaimsPrincipal user) => user.LerGuid(ClaimsOrange.ParceiroId);

    public static bool EhParceiro(this ClaimsPrincipal user) => user.LerPerfil() is PerfilUsuario.Colaborador or PerfilUsuario.Gestor;
}
