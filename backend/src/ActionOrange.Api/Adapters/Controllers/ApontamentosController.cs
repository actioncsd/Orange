using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionOrange.Api.Adapters.Controllers;

[ApiController]
[Route("api/apontamentos")]
[Authorize(Roles = "AdminGeral,Administrador,Gestor,Colaborador")]
public class ApontamentosController(IApontamentoService apontamentoService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? parceiroId, [FromQuery] Guid? projetoId,
        [FromQuery] DateOnly? dataInicio, [FromQuery] DateOnly? dataFim, CancellationToken cancellationToken)
    {
        if (User.EhParceiro())
            parceiroId = User.ParceiroId();

        try
        {
            return Ok(await apontamentoService.ListAsync(parceiroId, projetoId, dataInicio, dataFim, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpGet("resumo-dia")]
    public async Task<IActionResult> GetResumoDia([FromQuery] Guid parceiroId, [FromQuery] DateOnly data, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await apontamentoService.GetResumoHorasDiaAsync(ResolverParceiroId(parceiroId), data, cancellationToken));
        }
        catch (DomainException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CriarApontamentoCommand comandoDoCliente, CancellationToken cancellationToken)
    {
        // Colaborador nunca aponta em nome de outro: o parceiro do token sobrescreve o do corpo.
        var comando = comandoDoCliente with { ParceiroId = ResolverParceiroId(comandoDoCliente.ParceiroId) };

        try
        {
            var dto = await apontamentoService.CreateAsync(comando, cancellationToken);
            return CreatedAtAction(nameof(GetAll), new { id = dto.Id }, dto);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Gestor e Colaborador (universo "Parceiro") nunca apontam/consultam em nome de outro: o
    /// parceiro vem sempre do token. Para Administrador/AdminGeral o valor do request é aceito,
    /// mas o Service ainda valida se aquele Parceiro está no escopo do tenant do chamador.
    /// </summary>
    private Guid ResolverParceiroId(Guid parceiroIdDoRequest)
        => User.EhParceiro() ? User.ParceiroId() ?? Guid.Empty : parceiroIdDoRequest;
}
