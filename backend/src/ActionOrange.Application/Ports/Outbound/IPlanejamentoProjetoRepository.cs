using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Ports.Outbound;

/// <summary>Alocação da equipe do projeto com os dados do membro e as horas já apontadas por ele no projeto.</summary>
public record AlocacaoDaEquipe(
    Guid Id, Guid ProjetoId, Guid ParceiroId, string Nome, string? Email, FuncaoParceiro Funcao, PerfilUsuario Perfil,
    bool PossuiAcesso, bool MembroAtivo, decimal CustoHoraMembro, int QuantidadeHorasParceiro, decimal? CustoHoraParceiro,
    decimal CustoParceiroProjeto, bool Ativo, decimal HorasApontadas);

public interface IPlanejamentoProjetoRepository
{
    Task AddAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default);
    Task UpdateAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default);
    Task<PlanejamentoProjeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Alocação (ativa ou não) do parceiro no projeto, com organização explícita e sem o filtro de tenant.</summary>
    Task<PlanejamentoProjeto?> GetDoParceiroNoProjetoAsync(
        Guid organizacaoId, Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default);

    Task<bool> ExisteDoParceiroNoProjetoAsync(Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlocacaoDaEquipe>> ListarEquipeAsync(Guid projetoId, CancellationToken cancellationToken = default);
}
