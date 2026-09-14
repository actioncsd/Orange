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
        var ehParceiro = tenantContext.Perfil is PerfilUsuario.Gestor or PerfilUsuario.Colaborador;

        if (ehParceiro && tenantContext.ParceiroId is null)
            return [];

        var filtro = mapper.Map<FiltroProjeto>(query);

        var projetos = ehParceiro
            ? await projetoRepository.SearchVinculadosAoParceiroAsync(tenantContext.ParceiroId!.Value, filtro, cancellationToken)
            : await projetoRepository.SearchAsync(filtro, cancellationToken);

        return mapper.Map<IReadOnlyList<ProjetoDto>>(projetos);
    }

    public async Task<IReadOnlyList<ProjetoDto>> ListVinculadosAoParceiroAsync(Guid parceiroId, CancellationToken cancellationToken = default)
    {
        var ehProprioParceiro = tenantContext.Perfil is PerfilUsuario.Gestor or PerfilUsuario.Colaborador;

        if (ehProprioParceiro)
        {
            if (tenantContext.ParceiroId != parceiroId)
                throw new DomainException("Parceiro não encontrado.");
        }
        else
        {
            _ = await parceiroRepository.GetByIdAsync(parceiroId, cancellationToken)
                ?? throw new DomainException("Parceiro não encontrado.");
        }

        var filtro = new FiltroProjeto(ContaId: null, Busca: null, Ativo: true);
        var projetos = await projetoRepository.SearchVinculadosAoParceiroAsync(parceiroId, filtro, cancellationToken);

        return mapper.Map<IReadOnlyList<ProjetoDto>>(projetos);
    }

    public async Task<PlanejamentoProjetoDto> CreatePlanejamentoAsync(Guid projetoId, CriarPlanejamentoCommand comando, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(projetoId, cancellationToken);

        var parceiro = await parceiroRepository.GetByIdAsync(comando.ParceiroId, cancellationToken)
            ?? throw new DomainException("Parceiro não encontrado.");

        if (parceiro.OrganizacaoId != projeto.OrganizacaoId)
            throw new DomainException("O parceiro deve pertencer à mesma organização do projeto.");

        var vinculosDoProjeto = await planejamentoRepository.GetByProjetoIdAsync(projetoId, cancellationToken);
        if (vinculosDoProjeto.Any(v => v.ParceiroId == comando.ParceiroId))
            throw new DomainException($"O parceiro '{parceiro.Nome}' já possui um vínculo com este projeto. Edite o vínculo existente em vez de criar um novo.");

        var planejamento = PlanejamentoProjeto.Create(
            projeto.OrganizacaoId, projeto.Id, parceiro.Id, comando.QuantidadeHorasParceiro, parceiro.CustoHora, comando.CustoHoraParceiroEspecifico);

        await planejamentoRepository.AddAsync(planejamento, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<PlanejamentoProjetoDto>(planejamento);
    }

    public async Task<PlanejamentoProjetoDto> UpdatePlanejamentoAsync(Guid planejamentoId, AtualizarPlanejamentoCommand comando, CancellationToken cancellationToken = default)
    {
        var planejamento = await ObterPlanejamentoDoTenantAsync(planejamentoId, cancellationToken);

        var parceiro = await parceiroRepository.GetByIdAsync(planejamento.ParceiroId, cancellationToken)
            ?? throw new DomainException("Parceiro não encontrado.");

        planejamento.Atualizar(comando.QuantidadeHorasParceiro, comando.CustoHoraParceiroEspecifico, parceiro.CustoHora);
        await planejamentoRepository.UpdateAsync(planejamento, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<PlanejamentoProjetoDto>(planejamento);
    }

    public async Task<PlanejamentoProjetoDto> AtivarPlanejamentoAsync(Guid planejamentoId, CancellationToken cancellationToken = default)
    {
        var planejamento = await ObterPlanejamentoDoTenantAsync(planejamentoId, cancellationToken);

        planejamento.Ativar();
        await planejamentoRepository.UpdateAsync(planejamento, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<PlanejamentoProjetoDto>(planejamento);
    }

    public async Task<PlanejamentoProjetoDto> InativarPlanejamentoAsync(Guid planejamentoId, CancellationToken cancellationToken = default)
    {
        var planejamento = await ObterPlanejamentoDoTenantAsync(planejamentoId, cancellationToken);

        planejamento.Inativar();
        await planejamentoRepository.UpdateAsync(planejamento, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<PlanejamentoProjetoDto>(planejamento);
    }

    public async Task<IReadOnlyList<PlanejamentoProjetoDto>> ListPlanejamentosAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        await ObterProjetoDoTenantAsync(projetoId, cancellationToken);

        var planejamentos = await planejamentoRepository.GetByProjetoIdAsync(projetoId, cancellationToken);
        return mapper.Map<IReadOnlyList<PlanejamentoProjetoDto>>(planejamentos);
    }

    private async Task<Projeto> ObterProjetoDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var projeto = await projetoRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Projeto com id '{id}' não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(projeto.OrganizacaoId);

        return projeto;
    }

    private async Task<PlanejamentoProjeto> ObterPlanejamentoDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var planejamento = await planejamentoRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Planejamento com id '{id}' não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(planejamento.OrganizacaoId);

        return planejamento;
    }

    private async Task<Conta> ObterContaDoTenantAsync(Guid contaId, CancellationToken cancellationToken)
    {
        var conta = await contaRepository.GetByIdAsync(contaId, cancellationToken)
            ?? throw new DomainException($"Conta com id '{contaId}' não encontrada.");

        tenantContext.GarantirAcessoAOrganizacao(conta.OrganizacaoId);

        return conta;
    }

    private async Task<Parceiro> ObterGerenteValidoAsync(Guid gerenteResponsavelId, Guid organizacaoIdDoProjeto, CancellationToken cancellationToken)
    {
        var gerente = await parceiroRepository.GetByIdAsync(gerenteResponsavelId, cancellationToken)
            ?? throw new DomainException($"Parceiro (gerente) com id '{gerenteResponsavelId}' não encontrado.");

        if (gerente.OrganizacaoId != organizacaoIdDoProjeto)
            throw new DomainException("O gerente responsável deve pertencer à mesma organização do projeto.");

        if (!gerente.EhGerente)
            throw new DomainException("O responsável pelo projeto deve ser um parceiro com função de Gerente de Projetos.");

        return gerente;
    }

    private async Task<Organizacao> ObterOrganizacaoDaContaAsync(Conta conta, CancellationToken cancellationToken)
        => await organizacaoRepository.GetByIdAsync(conta.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização da conta não encontrada.");
}
