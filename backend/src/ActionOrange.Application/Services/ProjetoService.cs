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

public class ProjetoService(
    IProjetoRepository projetoRepository,
    IContaRepository contaRepository,
    IOrganizacaoRepository organizacaoRepository,
    IParceiroRepository parceiroRepository,
    IPlanejamentoProjetoRepository planejamentoRepository,
    ITenantContext tenantContext,
    IMapper mapper) : IProjetoService
{
    public async Task<ProjetoDto> CreateAsync(CriarProjetoCommand comando, CancellationToken cancellationToken = default)
    {
        var conta = await ObterContaDoTenantAsync(comando.ContaId, cancellationToken);
        var gerente = await ObterGerenteValidoAsync(comando.GerenteResponsavelId, cancellationToken);
        var organizacao = await ObterOrganizacaoDaContaAsync(conta, cancellationToken);

        var projeto = Projeto.Create(
            conta.OrganizacaoId, conta.Id, comando.CodigoProjeto, comando.Nome, comando.Descricao, gerente.Id,
            comando.TipoProjeto, comando.CustoComercialPlanejado, comando.ValorVenda, organizacao.PercentualImposto);

        await projetoRepository.AddAsync(projeto, cancellationToken);

        return mapper.Map<ProjetoDto>(projeto);
    }

    public async Task<ProjetoDto> UpdateAsync(Guid id, AtualizarProjetoCommand comando, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(id, cancellationToken);
        var conta = await ObterContaDoTenantAsync(projeto.ContaId, cancellationToken);
        var gerente = await ObterGerenteValidoAsync(comando.GerenteResponsavelId, cancellationToken);
        var organizacao = await ObterOrganizacaoDaContaAsync(conta, cancellationToken);

        projeto.Update(
            comando.CodigoProjeto, comando.Nome, comando.Descricao, gerente.Id,
            comando.TipoProjeto, comando.CustoComercialPlanejado, comando.ValorVenda, organizacao.PercentualImposto);

        await projetoRepository.UpdateAsync(projeto, cancellationToken);

        return mapper.Map<ProjetoDto>(projeto);
    }

    public async Task<ProjetoDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(id, cancellationToken);

        projeto.Ativar();
        await projetoRepository.UpdateAsync(projeto, cancellationToken);

        return mapper.Map<ProjetoDto>(projeto);
    }

    public async Task<ProjetoDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(id, cancellationToken);

        projeto.Inativar();
        await projetoRepository.UpdateAsync(projeto, cancellationToken);

        return mapper.Map<ProjetoDto>(projeto);
    }

    public async Task<IReadOnlyList<ProjetoDto>> SearchAsync(Guid? contaId, string? busca, bool? ativo, CancellationToken cancellationToken = default)
    {
        // Gestor/Colaborador (universo "Parceiro") só enxergam projetos aos quais têm vínculo —
        // Administrador/AdminGeral continuam vendo o universo da organização (ou de todas).
        var ehParceiro = tenantContext.Perfil is PerfilUsuario.Gestor or PerfilUsuario.Colaborador;

        if (ehParceiro && tenantContext.ParceiroId is null)
            return [];

        var projetos = ehParceiro
            ? await projetoRepository.SearchVinculadosAoParceiroAsync(tenantContext.ParceiroId!.Value, contaId, busca, ativo, cancellationToken)
            : await projetoRepository.SearchAsync(contaId, busca, ativo, cancellationToken);

        return mapper.Map<IReadOnlyList<ProjetoDto>>(projetos);
    }

    public async Task<IReadOnlyList<ProjetoDto>> ListVinculadosAoParceiroAsync(Guid parceiroId, CancellationToken cancellationToken = default)
    {
        // Usado pelo Admin/AdminGeral ao escolher um Consultor no formulário de apontamento —
        // mesma regra de vínculo ativo aplicada quando o próprio parceiro faz a busca.
        var projetos = await projetoRepository.SearchVinculadosAoParceiroAsync(parceiroId, contaId: null, busca: null, ativo: true, cancellationToken);
        return mapper.Map<IReadOnlyList<ProjetoDto>>(projetos);
    }

    public async Task<PlanejamentoProjetoDto> CreatePlanejamentoAsync(Guid projetoId, CriarPlanejamentoCommand comando, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(projetoId, cancellationToken);

        // Cross-tenant intencional: o vínculo é o que autoriza um Parceiro de outra organização
        // a atuar neste projeto — por isso a busca ignora o filtro de tenant do Parceiro.
        var parceiro = await parceiroRepository.GetByIdEntreOrganizacoesAsync(comando.ParceiroId, cancellationToken)
            ?? throw new DomainException($"Parceiro com id '{comando.ParceiroId}' não encontrado.");

        var vinculosDoProjeto = await planejamentoRepository.GetByProjetoIdAsync(projetoId, cancellationToken);
        if (vinculosDoProjeto.Any(v => v.ParceiroId == comando.ParceiroId))
            throw new DomainException($"O parceiro '{parceiro.Nome}' já possui um vínculo com este projeto. Edite o vínculo existente em vez de criar um novo.");

        var planejamento = PlanejamentoProjeto.Create(
            projeto.OrganizacaoId, projeto.Id, parceiro.Id, comando.QuantidadeHorasParceiro, parceiro.CustoHora, comando.CustoHoraParceiroEspecifico);

        await planejamentoRepository.AddAsync(planejamento, cancellationToken);

        return mapper.Map<PlanejamentoProjetoDto>(planejamento);
    }

    public async Task<PlanejamentoProjetoDto> UpdatePlanejamentoAsync(Guid planejamentoId, AtualizarPlanejamentoCommand comando, CancellationToken cancellationToken = default)
    {
        var planejamento = await ObterPlanejamentoDoTenantAsync(planejamentoId, cancellationToken);

        // Cross-tenant intencional (mesma exceção do fluxo de criação): o parceiro do vínculo pode
        // ser de outra organização — a busca ignora o filtro de tenant do Parceiro.
        var parceiro = await parceiroRepository.GetByIdEntreOrganizacoesAsync(planejamento.ParceiroId, cancellationToken)
            ?? throw new DomainException($"Parceiro com id '{planejamento.ParceiroId}' não encontrado.");

        planejamento.Atualizar(comando.QuantidadeHorasParceiro, comando.CustoHoraParceiroEspecifico, parceiro.CustoHora);
        await planejamentoRepository.UpdateAsync(planejamento, cancellationToken);

        return mapper.Map<PlanejamentoProjetoDto>(planejamento);
    }

    public async Task<PlanejamentoProjetoDto> AtivarPlanejamentoAsync(Guid planejamentoId, CancellationToken cancellationToken = default)
    {
        var planejamento = await ObterPlanejamentoDoTenantAsync(planejamentoId, cancellationToken);

        planejamento.Ativar();
        await planejamentoRepository.UpdateAsync(planejamento, cancellationToken);

        return mapper.Map<PlanejamentoProjetoDto>(planejamento);
    }

    public async Task<PlanejamentoProjetoDto> InativarPlanejamentoAsync(Guid planejamentoId, CancellationToken cancellationToken = default)
    {
        var planejamento = await ObterPlanejamentoDoTenantAsync(planejamentoId, cancellationToken);

        planejamento.Inativar();
        await planejamentoRepository.UpdateAsync(planejamento, cancellationToken);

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

    private async Task<Parceiro> ObterGerenteValidoAsync(Guid gerenteResponsavelId, CancellationToken cancellationToken)
    {
        var gerente = await parceiroRepository.GetByIdAsync(gerenteResponsavelId, cancellationToken)
            ?? throw new DomainException($"Parceiro (gerente) com id '{gerenteResponsavelId}' não encontrado.");

        if (!gerente.EhGerente)
            throw new DomainException("O responsável pelo projeto deve ser um parceiro com função de Gerente de Projetos.");

        return gerente;
    }

    private async Task<Organizacao> ObterOrganizacaoDaContaAsync(Conta conta, CancellationToken cancellationToken)
        => await organizacaoRepository.GetByIdAsync(conta.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização da conta não encontrada.");
}
