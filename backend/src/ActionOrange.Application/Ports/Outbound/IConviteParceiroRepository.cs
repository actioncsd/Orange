using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public record FiltroConvite(Guid? OrganizacaoId, Guid? ProjetoId);

public interface IConviteParceiroRepository
{
    Task AddAsync(ConviteParceiro convite, CancellationToken cancellationToken = default);
    Task UpdateAsync(ConviteParceiro convite, CancellationToken cancellationToken = default);
    Task<ConviteParceiro?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ConviteParceiro?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);

    Task<bool> ExisteConvitePendenteAsync(Guid projetoId, string email, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConviteParceiro>> SearchAsync(FiltroConvite filtro, CancellationToken cancellationToken = default);
}
