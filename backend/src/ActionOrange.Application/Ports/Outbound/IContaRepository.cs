using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IContaRepository
{
    Task AddAsync(Conta conta, CancellationToken cancellationToken = default);
    Task UpdateAsync(Conta conta, CancellationToken cancellationToken = default);
    Task<Conta?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>organizacaoId nulo = sem recorte de tenant (uso restrito ao AdminGeral).</summary>
    Task<IReadOnlyList<Conta>> SearchAsync(Guid? organizacaoId, string? busca, bool? ativo, CancellationToken cancellationToken = default);
}
