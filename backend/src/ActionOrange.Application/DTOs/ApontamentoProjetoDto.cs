namespace ActionOrange.Application.DTOs;

public record ApontamentoProjetoDto(
    Guid Id, Guid ParceiroId, DateOnly DataApontamento, Guid ProjetoId, string DescricaoAtividade, decimal HorasAlocadas);

public record ResumoHorasDiaDto(decimal HorasTotais, int? HorasContratadas, bool Completo, string? Mensagem);
