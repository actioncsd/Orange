namespace ActionOrange.Api.Adapters.Controllers.Requests;

public sealed class RelatorioProjetoQuery
{
    public Guid ProjetoId { get; init; }
    public DateOnly? DataInicio { get; init; }
    public DateOnly? DataFim { get; init; }
    public Guid? ConsultorId { get; init; }
}
