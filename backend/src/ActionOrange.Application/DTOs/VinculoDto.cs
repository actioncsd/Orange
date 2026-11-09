namespace ActionOrange.Application.DTOs;

public record VinculoDto(
    Guid Id, Guid ProjetoId, Guid ParceiroId, int HorasPlanejadas, decimal HorasRealizadas, decimal Saldo,
    decimal? CustoHoraEspecifico, decimal? CustoHoraEfetivo, decimal? CustoPlanejado, bool Ativo);

public record ProjetoDoVinculoDto(
    Guid Id, string CodigoProjeto, string Nome, Guid TipoDeProjetoId, string TipoProjeto, bool ControlaCustoEVenda,
    int HorasPlanejadas, decimal HorasRealizadas, decimal Saldo, decimal? CustoPlanejado);

public record ColaboradorDoVinculoDto(
    Guid Id, string Nome, string Funcao, decimal? CustoHora, int HorasPlanejadas, decimal HorasRealizadas, decimal Saldo,
    decimal? CustoPlanejado);

public record VinculosMatrizDto(
    IReadOnlyList<ProjetoDoVinculoDto> Projetos, IReadOnlyList<ColaboradorDoVinculoDto> Colaboradores,
    IReadOnlyList<VinculoDto> Vinculos, int HorasPlanejadasTotais, decimal HorasRealizadasTotais, decimal SaldoTotal,
    int Pagina, int Tamanho, int TotalDeLinhas);

public record ResultadoDoLoteItemDto(Guid ProjetoId, Guid ParceiroId, string Resultado, string? Mensagem, VinculoDto? Vinculo);

public record ResultadoDoLoteDto(int Criados, int JaExistiam, int Erros, IReadOnlyList<ResultadoDoLoteItemDto> Itens);
