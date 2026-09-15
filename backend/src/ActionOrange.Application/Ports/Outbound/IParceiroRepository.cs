using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public record FiltroParceiro(Guid? OrganizacaoId, string? Busca, bool? Ativo);

public interface IParceiroRepository
{
    Task AddAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task UpdateAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task<Parceiro?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Vínculo do usuário com a organização autenticada.</summary>
    Task<Parceiro?> GetByUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Vínculos ativos do usuário em organizações ativas, de todas as organizações (usado no login).</summary>
    Task<IReadOnlyList<Parceiro>> ListarVinculosAtivosDoUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    Task<bool> ExisteComCpfAsync(Guid organizacaoId, string cpf, CancellationToken cancellationToken = default);

    // Organização explícita, sem o filtro de tenant da sessão: aceite de convite (anônimo) e área pessoal.
    Task<Parceiro?> GetMembroDoUsuarioNaOrganizacaoAsync(Guid organizacaoId, Guid usuarioId, CancellationToken cancellationToken = default);
    Task<Parceiro?> GetByIdNaOrganizacaoAsync(Guid organizacaoId, Guid id, CancellationToken cancellationToken = default);
    Task<Parceiro?> GetByCpfNaOrganizacaoAsync(Guid organizacaoId, string cpf, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Parceiro>> SearchAsync(FiltroParceiro filtro, CancellationToken cancellationToken = default);
}
