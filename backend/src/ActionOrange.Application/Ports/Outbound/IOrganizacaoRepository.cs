using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IOrganizacaoRepository
{
    Task AddAsync(Organizacao organizacao, CancellationToken cancellationToken = default);
    Task<Organizacao?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExisteComCnpjAsync(string cnpj, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Organizacao>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Organizacao>> ListarPorIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
    Task UpdateAsync(Organizacao organizacao, CancellationToken cancellationToken = default);
}
