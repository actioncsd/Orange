namespace ActionOrange.Api.Adapters.Controllers.Requests;

public sealed class DashboardQuery
{
    public DateOnly? DataInicio { get; init; }
    public DateOnly? DataFim { get; init; }
    public Guid? ProjetoId { get; init; }
    public Guid? ParceiroId { get; init; }
}
