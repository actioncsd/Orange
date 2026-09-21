using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Ports.Outbound;

/// <param name="ProjetoIds">Restringe aos convites destes projetos (ex.: projetos que o gestor gerencia).</param>
public record FiltroConvite(Guid? ProjetoId, IReadOnlyCollection<Guid>? ProjetoIds, StatusConvite? Status);

public interface IConviteRepository
{
    Task AddAsync(Convite convite, CancellationToken cancellationToken = default);
    Task UpdateAsync(Convite convite, CancellationToken cancellationToken = default);
    Task<Convite?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Localiza pelo token recebido por e-mail (compara o hash). Ignora o tenant: o aceite é anônimo.</summary>
    Task<Convite?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);

    Task<bool> ExistePendenteAsync(string email, Guid? projetoId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Convite>> SearchAsync(FiltroConvite filtro, CancellationToken cancellationToken = default);
}
