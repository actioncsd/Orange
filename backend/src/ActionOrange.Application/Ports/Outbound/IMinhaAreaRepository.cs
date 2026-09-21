using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Ports.Outbound;

public record AlocacaoDoUsuario(
    Guid OrganizacaoId, string OrganizacaoNome, Guid ParceiroId, FuncaoParceiro Funcao,
    Guid ProjetoId, string CodigoProjeto, string ProjetoNome, int HorasPlanejadas, decimal HorasApontadas);

public record ApontamentoDoUsuario(
    Guid Id, Guid OrganizacaoId, string OrganizacaoNome, Guid ProjetoId, string CodigoProjeto, string ProjetoNome,
    DateOnly DataApontamento, string DescricaoAtividade, decimal HorasAlocadas);

/// <summary>
/// Consultas da área pessoal: atravessam organizações (ignoram o filtro de tenant), sempre restritas aos vínculos
/// ativos do próprio usuário em organizações não suspensas.
/// </summary>
public interface IMinhaAreaRepository
{
    Task<IReadOnlyList<AlocacaoDoUsuario>> ListarAlocacoesAtivasAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApontamentoDoUsuario>> ListarApontamentosAsync(
        Guid usuarioId, DateOnly dataInicio, DateOnly dataFim, CancellationToken cancellationToken = default);
}
