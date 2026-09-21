namespace ActionOrange.Api.Adapters.Controllers.Requests;

public sealed class ConvitesQuery
{
    public Guid? ProjetoId { get; init; }
    public bool ApenasPendentes { get; init; }
}
