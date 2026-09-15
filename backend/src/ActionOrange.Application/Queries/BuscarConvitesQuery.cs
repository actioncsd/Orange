namespace ActionOrange.Application.Queries;

public sealed record BuscarConvitesQuery(Guid? ProjetoId, bool ApenasPendentes = false);
