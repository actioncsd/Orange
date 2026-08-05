using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface IProjetoRepository
{
    Task AddAsync(Projeto projeto, CancellationToken cancellationToken = default);
    Task UpdateAsync(Projeto projeto, CancellationToken cancellationToken = default);
    Task<Projeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca por id ignorando o filtro de tenant — uso restrito ao fluxo de apontamento de horas,
    /// onde um Parceiro pode legitimamente atuar num Projeto de outra organização (vínculo ativo
    /// em PlanejamentoProjeto é quem autoriza, não a igualdade de tenant).
    /// </summary>
    Task<Projeto?> GetByIdEntreOrganizacoesAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Projeto>> SearchAsync(Guid? contaId, string? busca, bool? ativo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Só os projetos ATIVOS com vínculo ATIVO do Parceiro informado — ignora o filtro de tenant
    /// porque um Parceiro pode ter vínculo com projetos de outra organização (mesma exceção usada
    /// no fluxo de apontamento de horas). Vínculo inativo ou projeto inativo nunca aparecem aqui.
    /// </summary>
    Task<IReadOnlyList<Projeto>> SearchVinculadosAoParceiroAsync(
        Guid parceiroId, Guid? contaId, string? busca, bool? ativo, CancellationToken cancellationToken = default);
}
