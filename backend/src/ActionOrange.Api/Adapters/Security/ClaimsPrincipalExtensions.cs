using System.Security.Claims;
using ActionOrange.Infrastructure.Adapters.Security;

namespace ActionOrange.Api.Adapters.Security;

public static class ClaimsPrincipalExtensions
{
    public static Guid? ParceiroId(this ClaimsPrincipal user)
    {
        var valor = user.FindFirstValue(JwtTokenGenerator.ClaimParceiroId);
        return Guid.TryParse(valor, out var id) ? id : null;
    }

    public static Guid OrganizacaoId(this ClaimsPrincipal user)
        => Guid.Parse(user.FindFirstValue(JwtTokenGenerator.ClaimOrganizacaoId)!);

    public static bool EhColaborador(this ClaimsPrincipal user) => user.IsInRole("Colaborador");

    /// <summary>Gestor e Colaborador formam o "universo Parceiro": só enxergam o que realizam pessoalmente.</summary>
    public static bool EhParceiro(this ClaimsPrincipal user) => user.IsInRole("Colaborador") || user.IsInRole("Gestor");
}
