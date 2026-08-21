namespace ActionOrange.Api.Adapters.Controllers.Requests;

public sealed class ProjetosQuery
{
    public Guid? ContaId { get; init; }
    public string? Busca { get; init; }
    public bool? Ativo { get; init; }
}
