namespace ActionOrange.Application.Ports.Outbound;

/// <summary>Uma linha da "view fato" de apontamentos: já traz o custo calculado e as chaves de agregação.</summary>
public record ApontamentoFato(
    Guid OrganizacaoId,
    Guid ProjetoId,
    string CodigoProjeto,
    string NomeProjeto,
    Guid ParceiroId,
    string NomeParceiro,
    DateOnly DataApontamento,
    string DescricaoAtividade,
    decimal HorasAlocadas,
    decimal CustoApontamento);

public record FiltroDashboard(Guid? OrganizacaoId, Guid? ParceiroId, DateOnly DataInicio, DateOnly DataFim, Guid? ProjetoId = null);

public interface IDashboardRepository
{
    Task<IReadOnlyList<ApontamentoFato>> ObterFatosAsync(FiltroDashboard filtro, CancellationToken cancellationToken = default);
    Task<int> ContarProjetosAtivosAsync(Guid? organizacaoId, CancellationToken cancellationToken = default);
    Task<int> ContarParceirosAtivosAsync(Guid? organizacaoId, CancellationToken cancellationToken = default);
}
