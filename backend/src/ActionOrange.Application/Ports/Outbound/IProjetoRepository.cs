using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IProjetoRepository
{
    Task AddAsync(Projeto projeto, CancellationToken cancellationToken = default);
    Task UpdateAsync(Projeto projeto, CancellationToken cancellationToken = default);
    Task<Projeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Projeto?> GetByIdEntreOrganizacoesAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Projeto>> SearchAsync(Guid? contaId, string? busca, bool? ativo, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Projeto>> SearchVinculadosAoParceiroAsync(
        Guid parceiroId, Guid? contaId, string? busca, bool? ativo, CancellationToken cancellationToken = default);
}
