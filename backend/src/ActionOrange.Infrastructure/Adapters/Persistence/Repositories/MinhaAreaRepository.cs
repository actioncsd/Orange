using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

/// <summary>
/// Ignora o filtro de tenant de propósito: a área pessoal junta todas as organizações do usuário. Toda consulta parte
/// dos vínculos ativos do próprio usuário em organizações ativas e exige que projeto e alocação sejam da mesma organização.
/// </summary>
public class MinhaAreaRepository(AppDbContext context) : IMinhaAreaRepository
{
    public async Task<IReadOnlyList<AlocacaoDoUsuario>> ListarAlocacoesAtivasAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var alocacoes = await (
            from membro in context.Parceiros.IgnoreQueryFilters()
            join organizacao in context.Organizacoes on membro.OrganizacaoId equals organizacao.Id
            join planejamento in context.PlanejamentosProjeto.IgnoreQueryFilters() on membro.Id equals planejamento.ParceiroId
            join projeto in context.Projetos.IgnoreQueryFilters() on planejamento.ProjetoId equals projeto.Id
            where membro.UsuarioId == usuarioId && membro.Ativo && organizacao.Ativo
                && planejamento.Ativo && projeto.Ativo
                && planejamento.OrganizacaoId == membro.OrganizacaoId && projeto.OrganizacaoId == membro.OrganizacaoId
            select new
            {
                OrganizacaoId = organizacao.Id,
                OrganizacaoNome = organizacao.Nome,
                ParceiroId = membro.Id,
                membro.Funcao,
                ProjetoId = projeto.Id,
                projeto.CodigoProjeto,
                ProjetoNome = projeto.Nome,
                planejamento.QuantidadeHorasParceiro,
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (alocacoes.Count == 0)
            return [];

        var parceiroIds = alocacoes.Select(a => a.ParceiroId).Distinct().ToList();
        var horasApontadas = await context.ApontamentosProjeto.IgnoreQueryFilters()
            .Where(a => parceiroIds.Contains(a.ParceiroId))
            .GroupBy(a => new { a.ParceiroId, a.ProjetoId })
            .Select(g => new { g.Key.ParceiroId, g.Key.ProjetoId, Horas = g.Sum(a => a.HorasAlocadas) })
            .ToListAsync(cancellationToken);

        return alocacoes
            .Select(a => new AlocacaoDoUsuario(
                a.OrganizacaoId, a.OrganizacaoNome, a.ParceiroId, a.Funcao, a.ProjetoId, a.CodigoProjeto, a.ProjetoNome,
                a.QuantidadeHorasParceiro,
                horasApontadas.FirstOrDefault(h => h.ParceiroId == a.ParceiroId && h.ProjetoId == a.ProjetoId)?.Horas ?? 0m))
            .OrderBy(a => a.OrganizacaoNome)
            .ThenBy(a => a.ProjetoNome)
            .ToList();
    }

    public async Task<IReadOnlyList<ApontamentoDoUsuario>> ListarApontamentosAsync(
        Guid usuarioId, DateOnly dataInicio, DateOnly dataFim, CancellationToken cancellationToken = default)
        => await (
            from membro in context.Parceiros.IgnoreQueryFilters()
            join organizacao in context.Organizacoes on membro.OrganizacaoId equals organizacao.Id
            join apontamento in context.ApontamentosProjeto.IgnoreQueryFilters() on membro.Id equals apontamento.ParceiroId
            join projeto in context.Projetos.IgnoreQueryFilters() on apontamento.ProjetoId equals projeto.Id
            where membro.UsuarioId == usuarioId && membro.Ativo && organizacao.Ativo
                && apontamento.OrganizacaoId == membro.OrganizacaoId
                && apontamento.DataApontamento >= dataInicio && apontamento.DataApontamento <= dataFim
            orderby apontamento.DataApontamento descending, organizacao.Nome
            select new ApontamentoDoUsuario(
                apontamento.Id, organizacao.Id, organizacao.Nome, projeto.Id, projeto.CodigoProjeto, projeto.Nome,
                apontamento.DataApontamento, apontamento.DescricaoAtividade, apontamento.HorasAlocadas))
            .AsNoTracking()
            .ToListAsync(cancellationToken);
}
