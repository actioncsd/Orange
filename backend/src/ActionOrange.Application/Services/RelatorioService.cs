using ActionOrange.Application.Abstractions;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Services;

public class RelatorioService(
    IDashboardRepository dashboardRepository,
    IProjetoRepository projetoRepository,
    IParceiroRepository parceiroRepository,
    ITenantContext tenantContext) : IRelatorioService
{
    public async Task<RelatorioProjetoDto> ObterRelatorioProjetoAsync(
        Guid projetoId, DateOnly dataInicio, DateOnly dataFim, Guid? parceiroId = null, CancellationToken cancellationToken = default)
    {
        // Cross-tenant intencional (mesma exceção do fluxo de apontamento): o Admin da organização
        // dona do projeto pode consultar mesmo com consultores de outras organizações no vínculo.
        var projeto = await projetoRepository.GetByIdEntreOrganizacoesAsync(projetoId, cancellationToken)
            ?? throw new DomainException($"Projeto com id '{projetoId}' não encontrado.");

        if (!tenantContext.EhAdminGeral)
            tenantContext.GarantirAcessoAOrganizacao(projeto.OrganizacaoId);

        var filtro = new FiltroDashboard(null, parceiroId, dataInicio, dataFim, projetoId);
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

    public async Task<RelatorioParceiroDto> ObterRelatorioParceiroAsync(
        Guid parceiroId, DateOnly dataInicio, DateOnly dataFim, Guid? projetoId = null, CancellationToken cancellationToken = default)
    {
        var parceiro = await parceiroRepository.GetByIdEntreOrganizacoesAsync(parceiroId, cancellationToken)
            ?? throw new DomainException($"Parceiro com id '{parceiroId}' não encontrado.");

        // Gestor/Colaborador só chegam aqui com o próprio parceiroId (forçado no controller).
        // Administrador só pode consultar parceiros da própria organização; AdminGeral é irrestrito.
        if (!tenantContext.EhAdminGeral)
            tenantContext.GarantirAcessoAOrganizacao(parceiro.OrganizacaoId);

        var filtro = new FiltroDashboard(null, parceiroId, dataInicio, dataFim, projetoId);
        var fatos = await dashboardRepository.ObterFatosAsync(filtro, cancellationToken);

        var detalhamento = fatos
            .OrderBy(f => f.DataApontamento)
            .Select(f => new RelatorioApontamentoDto(f.NomeParceiro, f.DataApontamento, f.DescricaoAtividade, f.HorasAlocadas, f.CustoApontamento))
            .ToList();

        return new RelatorioParceiroDto(parceiro.Nome, detalhamento, fatos.Sum(f => f.HorasAlocadas), fatos.Sum(f => f.CustoApontamento));
    }
}
