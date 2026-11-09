using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

/// <summary>Traduz as exceções de regra de negócio: sem permissão (403), não encontrado (404) e demais violações (400).</summary>
public abstract class ApiControllerBase : ControllerBase
{
    protected async Task<IActionResult> Executar(Func<Task<IActionResult>> acao)
    {
        try
        {
            return await acao();
        }
        catch (AcessoNegadoException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (RecursoNaoEncontradoException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (CampoInvalidoException ex)
        {
            return CampoInvalido(ex);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    protected IActionResult CampoInvalido(CampoInvalidoException ex)
        => BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { [ex.Campo] = [ex.Message] })
        {
            Title = "Dados inválidos.",
            Status = StatusCodes.Status400BadRequest,
        });
}
