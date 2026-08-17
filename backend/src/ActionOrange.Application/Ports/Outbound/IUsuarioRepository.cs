using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IUsuarioRepository
{
    Task AddAsync(Usuario usuario, CancellationToken cancellationToken = default);
    Task UpdateAsync(Usuario usuario, CancellationToken cancellationToken = default);
    Task<Usuario?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Usuario?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Usuario>> SearchAsync(Guid organizacaoId, string? busca, bool? ativo, CancellationToken cancellationToken = default);
    Task<bool> ExisteAlgumUsuarioAsync(Guid organizacaoId, CancellationToken cancellationToken = default);
}
