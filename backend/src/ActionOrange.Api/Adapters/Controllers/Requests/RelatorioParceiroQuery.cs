namespace ActionOrange.Api.Adapters.Controllers.Requests;

public sealed class RelatorioParceiroQuery
{
    public Guid? ParceiroId { get; init; }
    public DateOnly? DataInicio { get; init; }
    public DateOnly? DataFim { get; init; }
    public Guid? ProjetoId { get; init; }
}
