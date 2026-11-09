using ActionOrange.Application.Queries;

namespace ActionOrange.Api.Adapters.Controllers.Requests;

public sealed class VinculosQuery
{
    public Guid? ProjetoId { get; init; }
    public Guid? ParceiroId { get; init; }
    public Guid? TipoDeProjetoId { get; init; }
    public bool? Ativo { get; init; }
    public string? Busca { get; init; }
    public VisaoDosVinculos Visao { get; init; } = VisaoDosVinculos.PorColaborador;
    public int Pagina { get; init; } = 1;
    public int Tamanho { get; init; } = 50;
}
