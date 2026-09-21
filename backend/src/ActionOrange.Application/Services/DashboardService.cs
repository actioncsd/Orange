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

        var projetosAtivos = await repository.ContarProjetosAtivosAsync(tenantContext.OrganizacaoId, cancellationToken);
        var parceirosAtivos = await repository.ContarParceirosAtivosAsync(tenantContext.OrganizacaoId, cancellationToken);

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

    // Todos os perfis ficam restritos à própria organização; Gestor/Colaborador veem apenas os próprios apontamentos.
    private FiltroDashboard MontarFiltroDoPerfil(ObterDashboardQuery query)
    {
        var parceiroId = tenantContext.Perfil is PerfilUsuario.Gestor or PerfilUsuario.Colaborador
            ? tenantContext.ParceiroId ?? Guid.Empty
            : query.ParceiroId;

        return new FiltroDashboard(tenantContext.OrganizacaoId, parceiroId, query.DataInicio, query.DataFim, query.ProjetoId);
    }
}
