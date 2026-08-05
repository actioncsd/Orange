namespace ActionOrange.Application.DTOs;

public record ResumoDashboardDto(
    decimal HorasNoPeriodo,
    decimal CustoNoPeriodo,
    int ProjetosAtivos,
    int ParceirosAtivos);

public record HorasPorProjetoDto(string CodigoProjeto, string NomeProjeto, decimal Horas, decimal Custo);

public record HorasPorDiaDto(DateOnly Data, decimal Horas);

public record HorasPorParceiroDto(string NomeParceiro, decimal Horas, decimal Custo);

public record DashboardDto(
    ResumoDashboardDto Resumo,
    IReadOnlyList<HorasPorProjetoDto> HorasPorProjeto,
    IReadOnlyList<HorasPorDiaDto> HorasPorDia,
    IReadOnlyList<HorasPorParceiroDto> HorasPorParceiro);
