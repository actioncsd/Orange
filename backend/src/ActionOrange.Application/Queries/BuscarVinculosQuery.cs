namespace ActionOrange.Application.Queries;

public enum VisaoDosVinculos
{
    PorColaborador = 1,
    PorProjeto = 2,
}

public sealed record BuscarVinculosQuery(
    Guid? ProjetoId, Guid? ParceiroId, Guid? TipoDeProjetoId, bool? Ativo, string? Busca,
    VisaoDosVinculos Visao = VisaoDosVinculos.PorColaborador, int Pagina = 1, int Tamanho = 50);
