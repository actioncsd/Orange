using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class ProjetoService(
    IProjetoRepository projetoRepository,
    IContaRepository contaRepository,
    IOrganizacaoRepository organizacaoRepository,
    IParceiroRepository parceiroRepository,
    IPlanejamentoProjetoRepository planejamentoRepository,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IMapper mapper) : IProjetoService
{
    public async Task<ProjetoDto> CreateAsync(CriarProjetoCommand comando, CancellationToken cancellationToken = default)
    {
        var conta = await ObterContaDoTenantAsync(comando.ContaId, cancellationToken);
        var gerente = await ObterGerenteValidoAsync(comando.GerenteResponsavelId, conta.OrganizacaoId, cancellationToken);
        var organizacao = await ObterOrganizacaoDaContaAsync(conta, cancellationToken);
        await GarantirCodigoDisponivelAsync(comando.CodigoProjeto, projetoId: null, cancellationToken);

        var projeto = Projeto.Create(
            conta.OrganizacaoId, conta.Id, comando.CodigoProjeto, comando.Nome, comando.Descricao, gerente.Id,
            comando.TipoProjeto, comando.CustoComercialPlanejado, comando.ValorVenda, organizacao.PercentualImposto);

        await projetoRepository.AddAsync(projeto, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ProjetoDto>(projeto);
    }

    public async Task<ProjetoDto> UpdateAsync(Guid id, AtualizarProjetoCommand comando, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(id, cancellationToken);
        var conta = await ObterContaDoTenantAsync(projeto.ContaId, cancellationToken);
        var gerente = await ObterGerenteValidoAsync(comando.GerenteResponsavelId, conta.OrganizacaoId, cancellationToken);
        var organizacao = await ObterOrganizacaoDaContaAsync(conta, cancellationToken);
        await GarantirCodigoDisponivelAsync(comando.CodigoProjeto, projeto.Id, cancellationToken);

        projeto.Update(
            comando.CodigoProjeto, comando.Nome, comando.Descricao, gerente.Id,
            comando.TipoProjeto, comando.CustoComercialPlanejado, comando.ValorVenda, organizacao.PercentualImposto);

        await projetoRepository.UpdateAsync(projeto, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ProjetoDto>(projeto);
    }

    public async Task<ProjetoDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(id, cancellationToken);

        projeto.Ativar();
        await projetoRepository.UpdateAsync(projeto, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ProjetoDto>(projeto);
    }

    public async Task<ProjetoDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(id, cancellationToken);

        projeto.Inativar();
        await projetoRepository.UpdateAsync(projeto, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ProjetoDto>(projeto);
    }

    public async Task<IReadOnlyList<ProjetoDto>> SearchAsync(BuscarProjetosQuery query, CancellationToken cancellationToken = default)
    {
        var filtro = mapper.Map<FiltroProjeto>(query);

        if (tenantContext.Perfil != PerfilUsuario.Administrador)
        {
            if (tenantContext.Perfil != PerfilUsuario.Gestor || tenantContext.ParceiroId is null)
                return [];

            filtro = filtro with { GerenteResponsavelId = tenantContext.ParceiroId };
        }

        var projetos = await projetoRepository.SearchAsync(filtro, cancellationToken);
        return mapper.Map<IReadOnlyList<ProjetoDto>>(projetos);
    }

    public async Task<ProjetoDetalheDto> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoGerenciavelAsync(id, cancellationToken);
        var conta = await contaRepository.GetByIdAsync(projeto.ContaId, cancellationToken);
        var gerente = await parceiroRepository.GetMembroAsync(projeto.GerenteResponsavelId, cancellationToken);

        return new ProjetoDetalheDto(
            projeto.Id, projeto.CodigoProjeto, projeto.Nome, projeto.Descricao, projeto.TipoProjeto.ToString(),
            projeto.ContaId, conta?.Nome ?? string.Empty, projeto.GerenteResponsavelId, gerente?.Nome ?? string.Empty,
            projeto.CustoComercialPlanejado, projeto.ValorVenda, projeto.Impostos, projeto.MargemPlanejada, projeto.Ativo,
            PodeEditarCadastro: tenantContext.Perfil == PerfilUsuario.Administrador);
    }

    public async Task<IReadOnlyList<AlocacaoEquipeDto>> ListarEquipeAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoGerenciavelAsync(projetoId, cancellationToken);

        var equipe = await planejamentoRepository.ListarEquipeAsync(projeto.Id, cancellationToken);
        return equipe.Select(MontarDto).ToList();
    }

    public async Task<IReadOnlyList<MembroDisponivelDto>> ListarDisponiveisParaEquipeAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoGerenciavelAsync(projetoId, cancellationToken);

        var membros = await parceiroRepository.ListarDisponiveisParaProjetoAsync(projeto.Id, cancellationToken);
        return membros.Select(m => new MembroDisponivelDto(m.Id, m.Nome, m.Funcao.ToString())).ToList();
    }

    public async Task<AlocacaoEquipeDto> AdicionarNaEquipeAsync(Guid projetoId, AdicionarNaEquipeCommand comando, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoGerenciavelAsync(projetoId, cancellationToken);

        // O filtro de tenant já esconde membros de outras organizações; a checagem explícita protege a regra.
        var membro = await parceiroRepository.GetByIdAsync(comando.ParceiroId, cancellationToken);
        if (membro is null || membro.OrganizacaoId != projeto.OrganizacaoId)
            throw new DomainException("Membro não encontrado nesta organização.");

        if (!membro.PossuiAcesso)
            throw new DomainException("Esta pessoa ainda não tem acesso à organização. Envie um convite para ela.");

        if (!membro.Ativo)
            throw new DomainException("Este membro está inativo na organização.");

        if (await planejamentoRepository.ExisteDoParceiroNoProjetoAsync(projeto.Id, membro.Id, cancellationToken))
            throw new DomainException("Esta pessoa já faz parte da equipe do projeto. Edite ou reative a alocação existente.");

        var alocacao = PlanejamentoProjeto.Create(
            projeto.OrganizacaoId, projeto.Id, membro.Id, comando.QuantidadeHorasParceiro, membro.CustoHora, comando.CustoHoraParceiroEspecifico);

        await planejamentoRepository.AddAsync(alocacao, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await ObterAlocacaoDtoAsync(projeto.Id, alocacao.Id, cancellationToken);
    }

    public async Task<AlocacaoEquipeDto> AtualizarAlocacaoAsync(
        Guid projetoId, Guid alocacaoId, AtualizarAlocacaoCommand comando, CancellationToken cancellationToken = default)
    {
        var (projeto, alocacao) = await ObterAlocacaoGerenciavelAsync(projetoId, alocacaoId, cancellationToken);

        var membro = await parceiroRepository.GetByIdAsync(alocacao.ParceiroId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Membro não encontrado.");

        alocacao.Atualizar(comando.QuantidadeHorasParceiro, comando.CustoHoraParceiroEspecifico, membro.CustoHora);
        await planejamentoRepository.UpdateAsync(alocacao, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await ObterAlocacaoDtoAsync(projeto.Id, alocacao.Id, cancellationToken);
    }

    public async Task<AlocacaoEquipeDto> AtivarAlocacaoAsync(Guid projetoId, Guid alocacaoId, CancellationToken cancellationToken = default)
    {
        var (projeto, alocacao) = await ObterAlocacaoGerenciavelAsync(projetoId, alocacaoId, cancellationToken);

        alocacao.Ativar();
        await planejamentoRepository.UpdateAsync(alocacao, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await ObterAlocacaoDtoAsync(projeto.Id, alocacao.Id, cancellationToken);
    }

    public async Task<AlocacaoEquipeDto> InativarAlocacaoAsync(Guid projetoId, Guid alocacaoId, CancellationToken cancellationToken = default)
    {
        var (projeto, alocacao) = await ObterAlocacaoGerenciavelAsync(projetoId, alocacaoId, cancellationToken);

        alocacao.Inativar();
        await planejamentoRepository.UpdateAsync(alocacao, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await ObterAlocacaoDtoAsync(projeto.Id, alocacao.Id, cancellationToken);
    }

    /// <summary>Administrador gerencia qualquer projeto da organização; Gestor, somente os projetos em que é o gerente responsável.</summary>
    private async Task<Projeto> ObterProjetoGerenciavelAsync(Guid projetoId, CancellationToken cancellationToken)
    {
        var projeto = await ObterProjetoDoTenantAsync(projetoId, cancellationToken);

        var podeGerenciar = tenantContext.Perfil switch
        {
            PerfilUsuario.Administrador => true,
            PerfilUsuario.Gestor => tenantContext.ParceiroId is not null && projeto.GerenteResponsavelId == tenantContext.ParceiroId,
            _ => false,
        };

        if (!podeGerenciar)
            throw new AcessoNegadoException("Você só pode gerenciar a equipe dos projetos em que é o gerente responsável.");

        return projeto;
    }

    private async Task<(Projeto Projeto, PlanejamentoProjeto Alocacao)> ObterAlocacaoGerenciavelAsync(
        Guid projetoId, Guid alocacaoId, CancellationToken cancellationToken)
    {
        var projeto = await ObterProjetoGerenciavelAsync(projetoId, cancellationToken);

        var alocacao = await planejamentoRepository.GetByIdAsync(alocacaoId, cancellationToken);
        if (alocacao is null || alocacao.ProjetoId != projeto.Id)
            throw new RecursoNaoEncontradoException("Alocação não encontrada neste projeto.");

        return (projeto, alocacao);
    }

    private async Task<AlocacaoEquipeDto> ObterAlocacaoDtoAsync(Guid projetoId, Guid alocacaoId, CancellationToken cancellationToken)
    {
        var equipe = await planejamentoRepository.ListarEquipeAsync(projetoId, cancellationToken);

        return MontarDto(equipe.FirstOrDefault(a => a.Id == alocacaoId)
            ?? throw new RecursoNaoEncontradoException("Alocação não encontrada neste projeto."));
    }

    private static AlocacaoEquipeDto MontarDto(AlocacaoDaEquipe a) => new(
        a.Id, a.ProjetoId, a.ParceiroId, a.Nome, a.Email, a.Funcao.ToString(), a.Perfil.ToString(), a.PossuiAcesso, a.MembroAtivo,
        a.QuantidadeHorasParceiro, a.CustoHoraParceiro, a.CustoHoraParceiro is > 0 ? a.CustoHoraParceiro.Value : a.CustoHoraMembro,
        a.CustoParceiroProjeto, a.HorasApontadas, a.Ativo);

    private async Task GarantirCodigoDisponivelAsync(string codigoProjeto, Guid? projetoId, CancellationToken cancellationToken)
    {
        if (await projetoRepository.ExisteComCodigoAsync(codigoProjeto, projetoId, cancellationToken))
            throw new DomainException("Já existe um projeto com este código nesta organização.");
    }

    private async Task<Projeto> ObterProjetoDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var projeto = await projetoRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Projeto não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(projeto.OrganizacaoId);

        return projeto;
    }

    private async Task<Conta> ObterContaDoTenantAsync(Guid contaId, CancellationToken cancellationToken)
    {
        var conta = await contaRepository.GetByIdAsync(contaId, cancellationToken)
            ?? throw new DomainException("Conta não encontrada.");

        tenantContext.GarantirAcessoAOrganizacao(conta.OrganizacaoId);

        return conta;
    }

    private async Task<Parceiro> ObterGerenteValidoAsync(Guid gerenteResponsavelId, Guid organizacaoIdDoProjeto, CancellationToken cancellationToken)
    {
        var gerente = await parceiroRepository.GetByIdAsync(gerenteResponsavelId, cancellationToken)
            ?? throw new DomainException("Gerente responsável não encontrado nesta organização.");

        if (gerente.OrganizacaoId != organizacaoIdDoProjeto)
            throw new DomainException("O gerente responsável deve pertencer à mesma organização do projeto.");

        if (!gerente.EhGerente)
            throw new DomainException("O responsável pelo projeto deve ser um membro com função de Gerente de Projetos.");

        return gerente;
    }

    private async Task<Organizacao> ObterOrganizacaoDaContaAsync(Conta conta, CancellationToken cancellationToken)
        => await organizacaoRepository.GetByIdAsync(conta.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização da conta não encontrada.");
}
