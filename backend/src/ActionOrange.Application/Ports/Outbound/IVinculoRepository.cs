namespace ActionOrange.Application.Ports.Outbound;

public record FiltroDaMatriz(
    IReadOnlyCollection<Guid>? ProjetosPermitidos, Guid? ProjetoId, Guid? ParceiroId, Guid? TipoDeProjetoId, bool? Ativo, string? Busca);

public record ProjetoDaMatriz(
    Guid Id, string CodigoProjeto, string Nome, Guid TipoDeProjetoId, string TipoProjeto, bool ControlaCustoEVenda);

public record ColaboradorDaMatriz(Guid Id, string Nome, string Funcao, decimal CustoHora);

public record VinculoDaMatriz(
    Guid Id, Guid ProjetoId, Guid ParceiroId, int HorasPlanejadas, decimal? CustoHoraEspecifico, decimal CustoHoraMembro,
    decimal CustoPlanejado, bool Ativo, decimal HorasRealizadas);

public record DadosDaMatriz(
    IReadOnlyList<ProjetoDaMatriz> Projetos, IReadOnlyList<ColaboradorDaMatriz> Colaboradores, IReadOnlyList<VinculoDaMatriz> Vinculos);

public interface IVinculoRepository
{
    Task<DadosDaMatriz> ObterMatrizAsync(FiltroDaMatriz filtro, CancellationToken cancellationToken = default);

    Task<VinculoDaMatriz?> ObterVinculoAsync(Guid vinculoId, CancellationToken cancellationToken = default);
}
