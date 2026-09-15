using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public record FiltroUsuario(Guid OrganizacaoId, string? Busca, bool? Ativo);

/// <summary>Usuário (identidade global) junto do seu vínculo com a organização consultada.</summary>
public record UsuarioMembro(Usuario Usuario, Parceiro Membro);

public interface IUsuarioRepository
{
    Task AddAsync(Usuario usuario, CancellationToken cancellationToken = default);
    Task UpdateAsync(Usuario usuario, CancellationToken cancellationToken = default);
    Task<Usuario?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Usuario?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExisteComCpfAsync(string cpf, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UsuarioMembro>> SearchMembrosAsync(FiltroUsuario filtro, CancellationToken cancellationToken = default);
}
