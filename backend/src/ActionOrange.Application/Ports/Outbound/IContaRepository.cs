using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public record FiltroConta(Guid? OrganizacaoId, string? Busca, bool? Ativo);

public interface IContaRepository
{
    Task AddAsync(Conta conta, CancellationToken cancellationToken = default);
    Task UpdateAsync(Conta conta, CancellationToken cancellationToken = default);
    Task<Conta?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Conta>> SearchAsync(FiltroConta filtro, CancellationToken cancellationToken = default);

    /// <summary>O CNPJ de uma conta é único dentro da organização autenticada: outra organização pode atender o mesmo cliente.</summary>
    Task<bool> ExisteComCnpjAsync(string cnpj, CancellationToken cancellationToken = default);
}
