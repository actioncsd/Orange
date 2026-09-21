using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Services;

/// <summary>
/// Não depende da organização ativa da sessão: tudo é filtrado pelo usuário autenticado. O cliente nunca informa
/// o parceiro — ele é o vínculo do próprio usuário na organização do projeto.
/// </summary>
public class MinhaAreaService(
    IMinhaAreaRepository minhaAreaRepository,
    IParceiroRepository parceiroRepository,
    IProjetoRepository projetoRepository,
    IPlanejamentoProjetoRepository planejamentoRepository,
    IApontamentoProjetoRepository apontamentoRepository,
    IOrganizacaoRepository organizacaoRepository,
    IDateProvider dateProvider,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext) : IMinhaAreaService
{
    private const int DiasPadraoDaConsulta = 30;

    public async Task<IReadOnlyList<MeuProjetoDto>> ListarProjetosAsync(CancellationToken cancellationToken = default)
    {
        var alocacoes = await minhaAreaRepository.ListarAlocacoesAtivasAsync(UsuarioId, cancellationToken);

        return alocacoes
            .Select(a => new MeuProjetoDto(
                a.OrganizacaoId, a.OrganizacaoNome, a.ProjetoId, a.CodigoProjeto, a.ProjetoNome,
                a.HorasPlanejadas, a.HorasApontadas, a.Funcao != FuncaoParceiro.Administrativo))
            .ToList();
    }

    public async Task<IReadOnlyList<MeuApontamentoDto>> ListarApontamentosAsync(
        ListarMeusApontamentosQuery query, CancellationToken cancellationToken = default)
    {
        var fim = query.DataFim ?? dateProvider.Today();
        var inicio = query.DataInicio ?? fim.AddDays(-(DiasPadraoDaConsulta - 1));

        if (inicio > fim)
            throw new DomainException("A data inicial não pode ser posterior à data final.");

        var apontamentos = await minhaAreaRepository.ListarApontamentosAsync(UsuarioId, inicio, fim, cancellationToken);
        return apontamentos.Select(MontarDto).ToList();
    }

    public async Task<MeuApontamentoDto> RegistrarApontamentoAsync(
        RegistrarMeuApontamentoCommand comando, CancellationToken cancellationToken = default)
    {
        var projeto = await projetoRepository.GetByIdIgnorandoTenantAsync(comando.ProjetoId, cancellationToken);

        // Mesma mensagem para projeto inexistente e projeto de organização sem vínculo: não revela projetos de terceiros.
        var membro = projeto is null
            ? null
            : (await parceiroRepository.ListarVinculosAtivosDoUsuarioAsync(UsuarioId, cancellationToken))
                .FirstOrDefault(v => v.OrganizacaoId == projeto.OrganizacaoId);

        if (projeto is null || membro is null)
            throw new DomainException("Projeto não encontrado.");

        if (membro.EhAdministrativo)
            throw new DomainException("Vínculos com função Administrativo não apontam horas.");

        if (!projeto.Ativo)
            throw new DomainException("Este projeto está inativo e não recebe apontamentos.");

        var alocacao = await planejamentoRepository.GetDoParceiroNoProjetoAsync(projeto.OrganizacaoId, projeto.Id, membro.Id, cancellationToken);
        if (alocacao is not { Ativo: true })
            throw new DomainException("Você não está alocado neste projeto.");

        var apontamento = ApontamentoProjeto.Create(
            projeto.OrganizacaoId, membro.Id, comando.DataApontamento, projeto.Id, comando.DescricaoAtividade,
            comando.HorasAlocadas, dateProvider.Today());

        await apontamentoRepository.AddAsync(apontamento, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        var organizacao = await organizacaoRepository.GetByIdAsync(projeto.OrganizacaoId, cancellationToken);

        return new MeuApontamentoDto(
            apontamento.Id, projeto.OrganizacaoId, organizacao?.Nome ?? string.Empty, projeto.Id, projeto.CodigoProjeto, projeto.Nome,
            apontamento.DataApontamento, apontamento.DescricaoAtividade, apontamento.HorasAlocadas);
    }

    public async Task<IReadOnlyList<ResumoDiaOrganizacaoDto>> ObterResumoDoDiaAsync(DateOnly data, CancellationToken cancellationToken = default)
    {
        var vinculosQueApontam = (await parceiroRepository.ListarVinculosAtivosDoUsuarioAsync(UsuarioId, cancellationToken))
            .Where(v => !v.EhAdministrativo)
            .ToList();

        if (vinculosQueApontam.Count == 0)
            return [];

        var organizacoes = (await organizacaoRepository.ListarPorIdsAsync(
            vinculosQueApontam.Select(v => v.OrganizacaoId).Distinct().ToList(), cancellationToken)).ToDictionary(o => o.Id, o => o.Nome);
        var apontamentosDoDia = await minhaAreaRepository.ListarApontamentosAsync(UsuarioId, data, data, cancellationToken);

        return vinculosQueApontam
            .Select(v =>
            {
                var resumo = ResumoHorasDiaDto.Calcular(
                    apontamentosDoDia.Where(a => a.OrganizacaoId == v.OrganizacaoId).Sum(a => a.HorasAlocadas), v.TipoContrato);

                return new ResumoDiaOrganizacaoDto(
                    v.OrganizacaoId, organizacoes.GetValueOrDefault(v.OrganizacaoId, string.Empty),
                    resumo.HorasTotais, resumo.HorasContratadas, resumo.Completo, resumo.Mensagem);
            })
            .OrderBy(r => r.OrganizacaoNome)
            .ToList();
    }

    private Guid UsuarioId => tenantContext.UsuarioId ?? throw new DomainException("Sessão não encontrada.");

    private static MeuApontamentoDto MontarDto(ApontamentoDoUsuario a) => new(
        a.Id, a.OrganizacaoId, a.OrganizacaoNome, a.ProjetoId, a.CodigoProjeto, a.ProjetoNome,
        a.DataApontamento, a.DescricaoAtividade, a.HorasAlocadas);
}
