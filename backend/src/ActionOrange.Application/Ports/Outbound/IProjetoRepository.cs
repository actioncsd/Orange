using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

/// <param name="GerenteResponsavelId">Restringe aos projetos em que este membro é um dos gerentes (visão do Gestor).</param>
public record FiltroProjeto(Guid? ContaId, string? Busca, bool? Ativo, Guid? GerenteResponsavelId = null);

public interface IProjetoRepository
{
    Task AddAsync(Projeto projeto, CancellationToken cancellationToken = default);
    Task UpdateAsync(Projeto projeto, CancellationToken cancellationToken = default);
    Task<Projeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Projeto?> GetByIdIgnorandoTenantAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Projeto>> SearchAsync(FiltroProjeto filtro, CancellationToken cancellationToken = default);
    /// <summary>Projetos da organização rastreados, para recalcular impostos e margem quando o % imposto muda.</summary>
    Task<IReadOnlyList<Projeto>> ListarDaOrganizacaoAsync(Guid organizacaoId, CancellationToken cancellationToken = default);

    /// <summary>O código do projeto é único dentro da organização autenticada.</summary>
    Task<bool> ExisteComCodigoAsync(string codigoProjeto, Guid? ignorarProjetoId = null, CancellationToken cancellationToken = default);

    Task<bool> ExisteAtivoComGerenteAsync(Guid parceiroId, CancellationToken cancellationToken = default);
}
