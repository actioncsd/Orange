using ActionOrange.Application.Abstractions;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Services;

public class RelatorioService(
    IDashboardRepository dashboardRepository,
    IProjetoRepository projetoRepository,
    IParceiroRepository parceiroRepository,
    ITenantContext tenantContext) : IRelatorioService
{
    public async Task<RelatorioProjetoDto> ObterRelatorioProjetoAsync(ObterRelatorioProjetoQuery query, CancellationToken cancellationToken = default)
    {
        var projeto = await projetoRepository.GetByIdEntreOrganizacoesAsync(query.ProjetoId, cancellationToken)
            ?? throw new DomainException($"Projeto com id '{query.ProjetoId}' não encontrado.");

        if (!tenantContext.EhAdminGeral)
            tenantContext.GarantirAcessoAOrganizacao(projeto.OrganizacaoId);

        var filtro = new FiltroDashboard(null, query.ParceiroId, query.DataInicio, query.DataFim, query.ProjetoId);
        var fatos = await dashboardRepository.ObterFatosAsync(filtro, cancellationToken);

        var detalhamento = fatos
            .OrderBy(f => f.DataApontamento).ThenBy(f => f.NomeParceiro)
            .Select(f => new RelatorioApontamentoDto(f.NomeParceiro, f.DataApontamento, f.DescricaoAtividade, f.HorasAlocadas, f.CustoApontamento))
            .ToList();

        var totaisPorConsultor = fatos
            .GroupBy(f => f.NomeParceiro)
            .Select(g => new RelatorioTotalConsultorDto(g.Key, g.Sum(f => f.HorasAlocadas), g.Sum(f => f.CustoApontamento)))
            .OrderByDescending(t => t.Horas)
            .ToList();

        return new RelatorioProjetoDto(
            projeto.CodigoProjeto, projeto.Nome, detalhamento, totaisPorConsultor,
            fatos.Sum(f => f.HorasAlocadas), fatos.Sum(f => f.CustoApontamento));
    }

    public async Task<RelatorioParceiroDto> ObterRelatorioParceiroAsync(ObterRelatorioParceiroQuery query, CancellationToken cancellationToken = default)
    {
        var parceiro = await parceiroRepository.GetByIdEntreOrganizacoesAsync(query.ParceiroId, cancellationToken)
            ?? throw new DomainException($"Parceiro com id '{query.ParceiroId}' não encontrado.");

        if (!tenantContext.EhAdminGeral)
            tenantContext.GarantirAcessoAOrganizacao(parceiro.OrganizacaoId);

        var filtro = new FiltroDashboard(null, query.ParceiroId, query.DataInicio, query.DataFim, query.ProjetoId);
        var fatos = await dashboardRepository.ObterFatosAsync(filtro, cancellationToken);

        var detalhamento = fatos
            .OrderBy(f => f.DataApontamento)
            .Select(f => new RelatorioApontamentoDto(f.NomeParceiro, f.DataApontamento, f.DescricaoAtividade, f.HorasAlocadas, f.CustoApontamento))
            .ToList();

        return new RelatorioParceiroDto(parceiro.Nome, detalhamento, fatos.Sum(f => f.HorasAlocadas), fatos.Sum(f => f.CustoApontamento));
    }
}
