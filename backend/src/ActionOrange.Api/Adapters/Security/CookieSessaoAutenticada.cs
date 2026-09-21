using System.Security.Claims;
using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ActionOrange.Api.Adapters.Security;

/// <summary>
/// Sessão em cookie HttpOnly criptografado pelo Data Protection. A cada entrada/saída o token antiforgery é
/// reemitido no cabeçalho <see cref="AutenticacaoOptions.CabecalhoCsrf"/>, porque ele é atrelado à identidade.
/// </summary>
public class CookieSessaoAutenticada(IHttpContextAccessor httpContextAccessor, IAntiforgery antiforgery) : ISessaoAutenticada
{
    private HttpContext Contexto => httpContextAccessor.HttpContext
        ?? throw new InvalidOperationException("A sessão só pode ser aberta durante uma requisição HTTP.");

    public async Task EntrarAsync(Usuario usuario, Parceiro? membroAtivo, CancellationToken cancellationToken = default)
    {
        var identidade = new ClaimsIdentity(MontarClaims(usuario, membroAtivo), CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identidade);

        await Contexto.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        Contexto.User = principal;
        RenovarTokenAntiforgery();
    }

    public async Task SairAsync(CancellationToken cancellationToken = default)
    {
        await Contexto.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        Contexto.User = new ClaimsPrincipal(new ClaimsIdentity());
        RenovarTokenAntiforgery();
    }

    private void RenovarTokenAntiforgery()
    {
        var tokens = antiforgery.GetAndStoreTokens(Contexto);
        Contexto.Response.Headers[AutenticacaoOptions.CabecalhoCsrf] = tokens.RequestToken;
    }

    private static List<Claim> MontarClaims(Usuario usuario, Parceiro? membroAtivo)
    {
        var claims = new List<Claim>
        {
            new(ClaimsOrange.UsuarioId, usuario.Id.ToString()),
            new(ClaimsOrange.Email, usuario.Email.Value),
            new(ClaimTypes.Name, usuario.Nome),
            new(ClaimsOrange.SecurityStamp, usuario.SecurityStamp.ToString()),
        };

        if (membroAtivo is not null)
        {
            claims.Add(new Claim(ClaimTypes.Role, membroAtivo.Perfil.ToString()));
            claims.Add(new Claim(ClaimsOrange.OrganizacaoId, membroAtivo.OrganizacaoId.ToString()));
            claims.Add(new Claim(ClaimsOrange.ParceiroId, membroAtivo.Id.ToString()));
        }

        if (usuario.EhAdminPlataforma)
            claims.Add(new Claim(ClaimTypes.Role, Papeis.AdminPlataforma));

        return claims;
    }
}
