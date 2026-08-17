using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class ApontamentoService(
    IApontamentoProjetoRepository apontamentoRepository,
    IParceiroRepository parceiroRepository,
    IProjetoRepository projetoRepository,
    IPlanejamentoProjetoRepository planejamentoRepository,
    IDateProvider dateProvider,
    ITenantContext tenantContext,
    IMapper mapper) : IApontamentoService
{
    public async Task<ApontamentoProjetoDto> CreateAsync(CriarApontamentoCommand comando, CancellationToken cancellationToken = default)
    {
        var parceiro = await ObterParceiroNoEscopoAsync(comando.ParceiroId, cancellationToken);

        if (parceiro.EhAdministrativo)
            throw new DomainException("Parceiros com função Administrativo não precisam apontar horas.");

        var projeto = await projetoRepository.GetByIdEntreOrganizacoesAsync(comando.ProjetoId, cancellationToken)
            ?? throw new DomainException($"Projeto com id '{comando.ProjetoId}' não encontrado.");

        if (tenantContext.Perfil is PerfilUsuario.Gestor or PerfilUsuario.Administrador)
            tenantContext.GarantirAcessoAOrganizacao(projeto.OrganizacaoId);

        var vinculo = await planejamentoRepository.GetVinculoAtivoAsync(projeto.Id, parceiro.Id, cancellationToken)
            ?? throw new DomainException("Parceiro não possui vínculo ativo com este projeto.");

        var apontamento = ApontamentoProjeto.Create(
            vinculo.OrganizacaoId, parceiro.Id, comando.DataApontamento, projeto.Id, comando.DescricaoAtividade, comando.HorasAlocadas, dateProvider.Today());

        await apontamentoRepository.AddAsync(apontamento, cancellationToken);

        return mapper.Map<ApontamentoProjetoDto>(apontamento);
    }

    public async Task<IReadOnlyList<ApontamentoProjetoDto>> ListAsync(
        Guid? parceiroId, Guid? projetoId, DateOnly? dataInicio, DateOnly? dataFim, CancellationToken cancellationToken = default)
    {
        if (parceiroId is not null)
            await ObterParceiroNoEscopoAsync(parceiroId.Value, cancellationToken);

        Guid? organizacaoId = !tenantContext.EhAdminGeral && parceiroId is null ? tenantContext.OrganizacaoId : null;

        var apontamentos = await apontamentoRepository.GetByFiltrosAsync(parceiroId, projetoId, dataInicio, dataFim, organizacaoId, cancellationToken);
        return mapper.Map<IReadOnlyList<ApontamentoProjetoDto>>(apontamentos);
    }

    public async Task<ResumoHorasDiaDto> GetResumoHorasDiaAsync(Guid parceiroId, DateOnly data, CancellationToken cancellationToken = default)
    {
        var parceiro = await ObterParceiroNoEscopoAsync(parceiroId, cancellationToken);

        var apontamentosDoDia = await apontamentoRepository.GetByParceiroEDataAsync(parceiroId, data, cancellationToken);
        var horasTotais = apontamentosDoDia.Sum(a => a.HorasAlocadas);
        var horasContratadas = parceiro.TipoContrato.CargaHorariaDiaria();

        if (horasContratadas is null)
            return new ResumoHorasDiaDto(horasTotais, null, true, null);

        var completo = horasTotais >= horasContratadas.Value;
        var mensagem = completo ? null : $"Completar {horasContratadas.Value} horas diárias";

        return new ResumoHorasDiaDto(horasTotais, horasContratadas, completo, mensagem);
    }

    private async Task<Parceiro> ObterParceiroNoEscopoAsync(Guid parceiroId, CancellationToken cancellationToken)
        => await parceiroRepository.GetByIdAsync(parceiroId, cancellationToken)
            ?? throw new DomainException($"Parceiro com id '{parceiroId}' não encontrado.");
}
