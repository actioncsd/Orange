using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

/// <summary>
/// Materializa a "view fato" de apontamentos por composição de LINQ. Os filtros de escopo
/// (organização / parceiro) chegam prontos do Service, que já decidiu o recorte conforme o perfil.
/// </summary>
public class DashboardRepository(AppDbContext context) : IDashboardRepository
{
    public async Task<IReadOnlyList<ApontamentoFato>> ObterFatosAsync(FiltroDashboard filtro, CancellationToken cancellationToken = default)
    {
        var apontamentos = context.ApontamentosProjeto.AsNoTracking()
            .Where(a => a.DataApontamento >= filtro.DataInicio && a.DataApontamento <= filtro.DataFim);

        if (filtro.OrganizacaoId is not null)
            apontamentos = apontamentos.Where(a => a.OrganizacaoId == filtro.OrganizacaoId);

        if (filtro.ParceiroId is not null)
            apontamentos = apontamentos.Where(a => a.ParceiroId == filtro.ParceiroId);

        if (filtro.ProjetoId is not null)
            apontamentos = apontamentos.Where(a => a.ProjetoId == filtro.ProjetoId);

        // Projetos/Parceiros ignoram o filtro de tenant porque um apontamento pode legitimamente
        // referenciar um Parceiro de outra organização (vínculo cross-org).
        var projetos = context.Projetos.IgnoreQueryFilters().AsNoTracking();
        var parceiros = context.Parceiros.IgnoreQueryFilters().AsNoTracking();
        var planejamentos = context.PlanejamentosProjeto.IgnoreQueryFilters().AsNoTracking();

        var query =
            from apontamento in apontamentos
            join projeto in projetos on apontamento.ProjetoId equals projeto.Id
            join parceiro in parceiros on apontamento.ParceiroId equals parceiro.Id
            select new ApontamentoFato(
                apontamento.OrganizacaoId,
                projeto.Id,
                projeto.CodigoProjeto,
                projeto.Nome,
                parceiro.Id,
                parceiro.Nome,
                apontamento.DataApontamento,
                apontamento.DescricaoAtividade,
                apontamento.HorasAlocadas,
                // Custo/hora específico do vínculo prevalece; sem ele, cai no custo do Parceiro.
                apontamento.HorasAlocadas * (planejamentos
                    .Where(pj => pj.ProjetoId == apontamento.ProjetoId
                        && pj.ParceiroId == apontamento.ParceiroId
                        && pj.CustoHoraParceiro > 0)
                    .Select(pj => pj.CustoHoraParceiro)
                    .FirstOrDefault() ?? parceiro.CustoHora));

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<int> ContarProjetosAtivosAsync(Guid? organizacaoId, CancellationToken cancellationToken = default)
    {
        var query = context.Projetos.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ativo);

        if (organizacaoId is not null)
            query = query.Where(x => x.OrganizacaoId == organizacaoId);

        return await query.CountAsync(cancellationToken);
    }

    public async Task<int> ContarParceirosAtivosAsync(Guid? organizacaoId, CancellationToken cancellationToken = default)
    {
        var query = context.Parceiros.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ativo);

        if (organizacaoId is not null)
            query = query.Where(x => x.OrganizacaoId == organizacaoId);

        return await query.CountAsync(cancellationToken);
    }
}
