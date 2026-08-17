using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IParceiroRepository
{
    Task AddAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task UpdateAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task<Parceiro?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Parceiro?> GetByIdEntreOrganizacoesAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Parceiro>> SearchAsync(Guid? organizacaoId, string? busca, bool? ativo, CancellationToken cancellationToken = default);
}
