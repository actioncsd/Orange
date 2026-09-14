using ActionOrange.Application.Abstractions;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Services;

public class DashboardService(IDashboardRepository repository, ITenantContext tenantContext) : IDashboardService
{
    public async Task<DashboardDto> ObterAsync(ObterDashboardQuery query, CancellationToken cancellationToken = default)
    {
        var filtro = MontarFiltroDoPerfil(query);

        var fatos = await repository.ObterFatosAsync(filtro, cancellationToken);

        // As contagens nunca podem extrapolar a organização do usuário (exceto para o AdminGeral).
        Guid? organizacaoDasContagens = tenantContext.EhAdminGeral ? null : tenantContext.OrganizacaoId;
        var projetosAtivos = await repository.ContarProjetosAtivosAsync(organizacaoDasContagens, cancellationToken);
        var parceirosAtivos = await repository.ContarParceirosAtivosAsync(organizacaoDasContagens, cancellationToken);

        var resumo = new ResumoDashboardDto(
            HorasNoPeriodo: fatos.Sum(f => f.HorasAlocadas),
            CustoNoPeriodo: fatos.Sum(f => f.CustoApontamento),
            ProjetosAtivos: projetosAtivos,
            ParceirosAtivos: parceirosAtivos);

        var horasPorProjeto = fatos
            .GroupBy(f => new { f.CodigoProjeto, f.NomeProjeto })
            .Select(g => new HorasPorProjetoDto(g.Key.CodigoProjeto, g.Key.NomeProjeto, g.Sum(f => f.HorasAlocadas), g.Sum(f => f.CustoApontamento)))
            .OrderByDescending(x => x.Horas)
            .ToList();

        var horasPorDia = fatos
            .GroupBy(f => f.DataApontamento)
            .Select(g => new HorasPorDiaDto(g.Key, g.Sum(f => f.HorasAlocadas)))
            .OrderBy(x => x.Data)
            .ToList();

        var horasPorParceiro = fatos
            .GroupBy(f => f.NomeParceiro)
            .Select(g => new HorasPorParceiroDto(g.Key, g.Sum(f => f.HorasAlocadas), g.Sum(f => f.CustoApontamento)))
            .OrderByDescending(x => x.Horas)
            .ToList();

        return new DashboardDto(resumo, horasPorProjeto, horasPorDia, horasPorParceiro);
    }

    private FiltroDashboard MontarFiltroDoPerfil(ObterDashboardQuery query) => tenantContext.Perfil switch
    {
        PerfilUsuario.AdminGeral => new FiltroDashboard(null, query.ParceiroId, query.DataInicio, query.DataFim, query.ProjetoId),
        PerfilUsuario.Gestor or PerfilUsuario.Colaborador => new FiltroDashboard(null, tenantContext.ParceiroId, query.DataInicio, query.DataFim, query.ProjetoId),
        _ => new FiltroDashboard(tenantContext.OrganizacaoId, query.ParceiroId, query.DataInicio, query.DataFim, query.ProjetoId),
    };
}
