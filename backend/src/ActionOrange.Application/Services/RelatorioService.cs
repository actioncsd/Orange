using ActionOrange.Application.Abstractions;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Services;

public class RelatorioService(
    IDashboardRepository dashboardRepository,
    IProjetoRepository projetoRepository,
    ITipoDeProjetoRepository tipoDeProjetoRepository,
    IParceiroRepository parceiroRepository,
    ITenantContext tenantContext) : IRelatorioService
{
    public async Task<RelatorioProjetoDto> ObterRelatorioProjetoAsync(ObterRelatorioProjetoQuery query, CancellationToken cancellationToken = default)
    {
        var projeto = await projetoRepository.GetByIdAsync(query.ProjetoId, cancellationToken)
            ?? throw new DomainException("Projeto não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(projeto.OrganizacaoId);

        var tipo = await tipoDeProjetoRepository.GetByIdAsync(projeto.TipoDeProjetoId, cancellationToken);
        // Custo, venda, impostos e margem só fazem sentido em projetos de tipos que controlam esses valores (US-04C).
        var controla = tipo?.ControlaCustoEVenda == true;

        var filtro = new FiltroDashboard(tenantContext.OrganizacaoId, query.ParceiroId, query.DataInicio, query.DataFim, query.ProjetoId);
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
            fatos.Sum(f => f.HorasAlocadas), fatos.Sum(f => f.CustoApontamento),
            controla,
            controla ? projeto.CustoComercialPlanejado : null,
            controla ? projeto.ValorVenda : null,
            controla ? projeto.Impostos : null,
            controla ? projeto.MargemPlanejada : null);
    }

    public async Task<RelatorioParceiroDto> ObterRelatorioParceiroAsync(ObterRelatorioParceiroQuery query, CancellationToken cancellationToken = default)
    {
        // Só o Administrador escolhe de quem é o relatório; Gestor e Colaborador sempre veem o próprio.
        var parceiroId = tenantContext.Perfil == PerfilUsuario.Administrador ? query.ParceiroId : tenantContext.ParceiroId;
        if (parceiroId is null)
            throw new DomainException("Informe o parceiro para consultar o relatório.");

        var parceiro = await parceiroRepository.GetByIdAsync(parceiroId.Value, cancellationToken)
            ?? throw new DomainException("Parceiro não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(parceiro.OrganizacaoId);

        var filtro = new FiltroDashboard(tenantContext.OrganizacaoId, parceiro.Id, query.DataInicio, query.DataFim, query.ProjetoId);
        var fatos = await dashboardRepository.ObterFatosAsync(filtro, cancellationToken);

        var detalhamento = fatos
            .OrderBy(f => f.DataApontamento)
            .Select(f => new RelatorioApontamentoDto(f.NomeParceiro, f.DataApontamento, f.DescricaoAtividade, f.HorasAlocadas, f.CustoApontamento))
            .ToList();

        return new RelatorioParceiroDto(parceiro.Nome, detalhamento, fatos.Sum(f => f.HorasAlocadas), fatos.Sum(f => f.CustoApontamento));
    }
}
