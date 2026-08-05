using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ActionOrange.Api.Adapters.Filters;

/// <summary>
/// Executa o validator registrado para cada argumento de ação antes do controller rodar.
/// Devolve 400 com a lista de erros por campo, no mesmo formato do ValidationProblemDetails.
/// </summary>
public class ValidacaoFilter(IServiceProvider serviceProvider) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var erros = new Dictionary<string, string[]>();

        foreach (var argumento in context.ActionArguments.Values.Where(v => v is not null))
        {
            var tipoValidator = typeof(IValidator<>).MakeGenericType(argumento!.GetType());

            if (serviceProvider.GetService(tipoValidator) is not IValidator validator)
                continue;

            var contexto = new ValidationContext<object>(argumento);
            var resultado = await validator.ValidateAsync(contexto, context.HttpContext.RequestAborted);

            if (resultado.IsValid) continue;

            foreach (var grupo in resultado.Errors.GroupBy(e => e.PropertyName))
                erros[grupo.Key] = grupo.Select(e => e.ErrorMessage).ToArray();
        }

        if (erros.Count > 0)
        {
            context.Result = new BadRequestObjectResult(new ValidationProblemDetails(erros)
            {
                Title = "Dados inválidos.",
                Status = StatusCodes.Status400BadRequest,
            });
            return;
        }

        await next();
    }
}
