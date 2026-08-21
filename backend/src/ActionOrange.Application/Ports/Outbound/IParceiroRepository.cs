using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public record FiltroParceiro(Guid? OrganizacaoId, string? Busca, bool? Ativo);

public interface IParceiroRepository
{
    Task AddAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task UpdateAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task<Parceiro?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Parceiro?> GetByIdEntreOrganizacoesAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Parceiro>> SearchAsync(FiltroParceiro filtro, CancellationToken cancellationToken = default);
}
