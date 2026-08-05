using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IParceiroRepository
{
    Task AddAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task UpdateAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task<Parceiro?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca por id ignorando o filtro de tenant — uso restrito ao ato de vincular um Parceiro
    /// (de qualquer organização) a um Projeto via PlanejamentoProjeto. Nunca usar para listagens.
    /// </summary>
    Task<Parceiro?> GetByIdEntreOrganizacoesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>organizacaoId nulo = sem recorte de tenant (uso restrito ao AdminGeral).</summary>
    Task<IReadOnlyList<Parceiro>> SearchAsync(Guid? organizacaoId, string? busca, bool? ativo, CancellationToken cancellationToken = default);
}
