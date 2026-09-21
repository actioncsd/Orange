using System.Security.Claims;
using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ActionOrange.Api.Adapters.Security;

/// <summary>
/// Revalida o cookie de sessão contra o banco (usuário ativo, security stamp, vínculo e organização ativos). O resultado
/// positivo fica em cache por alguns segundos para não consultar o banco em toda requisição.
/// </summary>
public class ValidadorDeSessao(IAuthService authService, IMemoryCache cache, IOptions<AutenticacaoOptions> opcoes)
{
    public async Task<bool> EhValidaAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var usuarioId = principal.LerGuid(ClaimsOrange.UsuarioId);
        var securityStamp = principal.LerGuid(ClaimsOrange.SecurityStamp);

        if (usuarioId is null || securityStamp is null)
            return false;

        var query = new ValidarSessaoQuery(
            usuarioId.Value, securityStamp.Value, principal.LerGuid(ClaimsOrange.OrganizacaoId),
            principal.LerGuid(ClaimsOrange.ParceiroId), principal.LerPerfil(), principal.IsInRole(Papeis.AdminPlataforma));

        var duracaoCache = TimeSpan.FromSeconds(opcoes.Value.CacheValidacaoSessaoSegundos);

        if (duracaoCache <= TimeSpan.Zero)
            return await authService.ValidarSessaoAsync(query, cancellationToken);

        var chave = $"sessao:{query}";

        if (cache.TryGetValue(chave, out bool _))
            return true;

        var valida = await authService.ValidarSessaoAsync(query, cancellationToken);

        // Só guarda sessões válidas: uma sessão recusada tem o cookie removido e não volta a ser consultada.
        if (valida)
            cache.Set(chave, true, duracaoCache);

        return valida;
    }
}
