using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ActionOrange.Api.Adapters.Filters;

/// <summary>
/// Exige o token antiforgery (cabeçalho X-XSRF-TOKEN) em toda requisição que altera dados. A sessão vai em cookie,
/// então sem essa checagem outro site do mesmo domínio poderia disparar ações em nome do usuário.
/// Endpoints sem sessão a proteger (login, cadastro, aceite de convite) usam <see cref="IgnoreAntiforgeryTokenAttribute"/>.
/// </summary>
public class AntiforgeryFilter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    private static readonly HashSet<string> MetodosSeguros = new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS", "TRACE" };

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (MetodosSeguros.Contains(context.HttpContext.Request.Method))
            return;

        if (context.ActionDescriptor.EndpointMetadata.OfType<IgnoreAntiforgeryTokenAttribute>().Any())
            return;

        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            context.Result = new BadRequestObjectResult(new { error = "Token de segurança (CSRF) ausente ou inválido. Recarregue a página e tente novamente." });
        }
    }
}
