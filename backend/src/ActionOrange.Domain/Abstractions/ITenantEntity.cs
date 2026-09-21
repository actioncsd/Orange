namespace ActionOrange.Domain.Abstractions;

/// <summary>
/// Entidade que pertence a uma única organização (tenant). A persistência aplica automaticamente
/// o filtro da organização do usuário autenticado a todas as consultas dessas entidades.
/// </summary>
public interface ITenantEntity
{
    Guid OrganizacaoId { get; }
}
