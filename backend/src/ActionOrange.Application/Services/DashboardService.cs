using ActionOrange.Application.Abstractions;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Services;

public class DashboardService(IDashboardRepository repository, ITenantContext tenantContext) : IDashboardService
{
    public async Task<DashboardDto> ObterAsync(DateOnly dataInicio, DateOnly dataFim, Guid? projetoId = null, Guid? parceiroId = null, CancellationToken cancellationToken = default)
    {
        var filtro = MontarFiltroDoPerfil(dataInicio, dataFim, projetoId, parceiroId);

        var fatos = await repository.ObterFatosAsync(filtro, cancellationToken);
        var projetosAtivos = await repository.ContarProjetosAtivosAsync(filtro.OrganizacaoId, cancellationToken);
        var parceirosAtivos = await repository.ContarParceirosAtivosAsync(filtro.OrganizacaoId, cancellationToken);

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

    private FiltroDashboard MontarFiltroDoPerfil(DateOnly dataInicio, DateOnly dataFim, Guid? projetoId, Guid? parceiroId) => tenantContext.Perfil switch
    {
        PerfilUsuario.AdminGeral => new FiltroDashboard(null, parceiroId, dataInicio, dataFim, projetoId),
        PerfilUsuario.Gestor or PerfilUsuario.Colaborador => new FiltroDashboard(null, tenantContext.ParceiroId, dataInicio, dataFim, projetoId),
        _ => new FiltroDashboard(tenantContext.OrganizacaoId, parceiroId, dataInicio, dataFim, projetoId),
    };
}
