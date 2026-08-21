using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public record FiltroProjeto(Guid? ContaId, string? Busca, bool? Ativo);

public interface IProjetoRepository
{
    Task AddAsync(Projeto projeto, CancellationToken cancellationToken = default);
    Task UpdateAsync(Projeto projeto, CancellationToken cancellationToken = default);
    Task<Projeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Projeto?> GetByIdEntreOrganizacoesAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Projeto>> SearchAsync(FiltroProjeto filtro, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Projeto>> SearchVinculadosAoParceiroAsync(
        Guid parceiroId, FiltroProjeto filtro, CancellationToken cancellationToken = default);
}
