using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IContaRepository
{
    Task AddAsync(Conta conta, CancellationToken cancellationToken = default);
    Task UpdateAsync(Conta conta, CancellationToken cancellationToken = default);
    Task<Conta?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Conta>> SearchAsync(Guid? organizacaoId, string? busca, bool? ativo, CancellationToken cancellationToken = default);
}
