namespace ActionOrange.Application.DTOs;

public record RelatorioApontamentoDto(string NomeParceiro, DateOnly DataApontamento, string DescricaoAtividade, decimal HorasAlocadas, decimal CustoApontamento);

public record RelatorioTotalConsultorDto(string NomeParceiro, decimal Horas, decimal Custo);

public record RelatorioProjetoDto(
    string CodigoProjeto,
    string NomeProjeto,
    IReadOnlyList<RelatorioApontamentoDto> Detalhamento,
    IReadOnlyList<RelatorioTotalConsultorDto> TotaisPorConsultor,
    decimal HorasTotais,
    decimal CustoTotal,
    bool ControlaCustoEVenda,
    decimal? CustoComercialPlanejado,
    decimal? ValorVenda,
    decimal? Impostos,
    decimal? MargemPlanejada);

public record RelatorioParceiroDto(
    string NomeParceiro,
    IReadOnlyList<RelatorioApontamentoDto> Detalhamento,
    decimal HorasTotais,
    decimal CustoTotal);
