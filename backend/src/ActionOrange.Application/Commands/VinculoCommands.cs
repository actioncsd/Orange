namespace ActionOrange.Application.Commands;

public sealed record SalvarVinculoCommand(Guid ProjetoId, Guid ParceiroId, int QuantidadeHorasParceiro, decimal? CustoHoraParceiroEspecifico);

public enum ModoDoLote
{
    ColaboradoresEmUmProjeto = 1,
    ColaboradorEmVariosProjetos = 2,
}

public sealed record VincularEmLoteCommand(
    ModoDoLote Modo, IReadOnlyList<Guid> ProjetoIds, IReadOnlyList<Guid> ParceiroIds, int QuantidadeHorasParceiro,
    decimal? CustoHoraParceiroEspecifico);
