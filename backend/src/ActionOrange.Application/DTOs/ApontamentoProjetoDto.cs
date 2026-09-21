using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.DTOs;

public record ApontamentoProjetoDto(
    Guid Id, Guid ParceiroId, DateOnly DataApontamento, Guid ProjetoId, string DescricaoAtividade, decimal HorasAlocadas);

public record ResumoHorasDiaDto(decimal HorasTotais, int? HorasContratadas, bool Completo, string? Mensagem)
{
    /// <summary>Contratos sem carga diária (consultor pontual) estão sempre completos.</summary>
    public static ResumoHorasDiaDto Calcular(decimal horasTotais, TipoContratoParceiro tipoContrato)
    {
        if (tipoContrato.CargaHorariaDiaria() is not { } horasContratadas)
            return new ResumoHorasDiaDto(horasTotais, null, true, null);

        var completo = horasTotais >= horasContratadas;
        return new ResumoHorasDiaDto(horasTotais, horasContratadas, completo, completo ? null : $"Completar {horasContratadas} horas diárias");
    }
}
