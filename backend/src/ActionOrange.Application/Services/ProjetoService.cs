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
    ITipoDeProjetoRepository tipoDeProjetoRepository,
    ITipoGerenteRepository tipoGerenteRepository,
    IProjetoGerenteRepository projetoGerenteRepository,
    IArquivoPropostaRepository arquivoPropostaRepository,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IMapper mapper) : IProjetoService
{
    public async Task<ProjetoDto> CreateAsync(CriarProjetoCommand comando, CancellationToken cancellationToken = default)
    {
        var conta = await ObterContaDoTenantAsync(comando.ContaId, cancellationToken);
        var tipo = await ObterTipoAtivoAsync(comando.TipoDeProjetoId, cancellationToken);
        var gerentes = await ValidarGerentesAsync(tipo, comando.Gerentes, conta.OrganizacaoId, cancellationToken);
        var organizacao = await ObterOrganizacaoDaContaAsync(conta, cancellationToken);
        await GarantirCodigoDisponivelAsync(comando.CodigoProjeto, projetoId: null, cancellationToken);

        var projeto = Projeto.Create(
            conta.OrganizacaoId, conta.Id, comando.CodigoProjeto, comando.Nome, comando.Descricao, gerentes.Principal,
            tipo.Id, comando.CodigoProposta, tipo.ControlaCustoEVenda, comando.CustoComercialPlanejado, comando.ValorVenda,
            organizacao.PercentualImposto);

        await projetoRepository.AddAsync(projeto, cancellationToken);

        foreach (var (tipoGerenteId, parceiro) in gerentes.Itens)
            await projetoGerenteRepository.AddAsync(ProjetoGerente.Create(projeto.OrganizacaoId, projeto.Id, tipoGerenteId, parceiro.Id), cancellationToken);

        tipo.RegistrarCodigoUsado(projeto.CodigoProjeto);
        await tipoDeProjetoRepository.UpdateAsync(tipo, cancellationToken);

        await unitOfWork.SalvarAsync(cancellationToken);

        return MontarDto(projeto, tipo, temArquivo: false);
    }

    public async Task<ProjetoDto> UpdateAsync(Guid id, AtualizarProjetoCommand comando, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(id, cancellationToken);
        var conta = await ObterContaDoTenantAsync(projeto.ContaId, cancellationToken);
        var tipo = await ObterTipoParaProjetoAsync(comando.TipoDeProjetoId, projeto, cancellationToken);
        var gerentes = await ValidarGerentesAsync(tipo, comando.Gerentes, conta.OrganizacaoId, cancellationToken, projeto);
        var organizacao = await ObterOrganizacaoDaContaAsync(conta, cancellationToken);
        await GarantirCodigoDisponivelAsync(comando.CodigoProjeto, projeto.Id, cancellationToken);

        var codigoAnterior = projeto.CodigoProjeto;

        projeto.Update(
            comando.CodigoProjeto, comando.Nome, comando.Descricao, gerentes.Principal, tipo.Id, comando.CodigoProposta,
            tipo.ControlaCustoEVenda, comando.CustoComercialPlanejado, comando.ValorVenda, organizacao.PercentualImposto);

        await SincronizarGerentesAsync(projeto, gerentes, cancellationToken);

        if (!string.Equals(codigoAnterior, projeto.CodigoProjeto, StringComparison.Ordinal))
        {
            tipo.RegistrarCodigoUsado(projeto.CodigoProjeto);
            await tipoDeProjetoRepository.UpdateAsync(tipo, cancellationToken);
        }

        await projetoRepository.UpdateAsync(projeto, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        var metadados = await arquivoPropostaRepository.ListarMetadadosAsync([projeto.Id], cancellationToken);
        return MontarDto(projeto, tipo, metadados.Count > 0);
    }

    public async Task<ProjetoDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(id, cancellationToken);

        projeto.Ativar();
        await projetoRepository.UpdateAsync(projeto, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await MontarDtoAsync(projeto, cancellationToken);
    }

    public async Task<ProjetoDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(id, cancellationToken);

        projeto.Inativar();
        await projetoRepository.UpdateAsync(projeto, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await MontarDtoAsync(projeto, cancellationToken);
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

        if (projetos.Count == 0)
            return [];

        var tipos = (await tipoDeProjetoRepository.ListarAsync(null, cancellationToken)).ToDictionary(t => t.Id);
        var comArquivo = (await arquivoPropostaRepository.ListarMetadadosAsync(projetos.Select(p => p.Id).ToList(), cancellationToken))
            .Select(m => m.ProjetoId)
            .ToHashSet();

        return projetos.Select(p => MontarDto(p, tipos[p.TipoDeProjetoId], comArquivo.Contains(p.Id))).ToList();
    }

    public async Task<ProjetoDetalheDto> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoGerenciavelAsync(id, cancellationToken);
        var conta = await contaRepository.GetByIdAsync(projeto.ContaId, cancellationToken);
        var tipo = await tipoDeProjetoRepository.GetByIdAsync(projeto.TipoDeProjetoId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Tipo de projeto não encontrado.");
        var principal = await parceiroRepository.GetMembroAsync(projeto.GerenteResponsavelId, cancellationToken);
        var gerentes = await MontarGerentesAsync(projeto, tipo, cancellationToken);
        var arquivo = (await arquivoPropostaRepository.ListarMetadadosAsync([projeto.Id], cancellationToken)).FirstOrDefault();
        var (custo, venda, impostos, margem) = Valores(projeto, tipo);

        return new ProjetoDetalheDto(
            projeto.Id, projeto.CodigoProjeto, projeto.Nome, projeto.Descricao, tipo.Id, tipo.Nome, tipo.Sigla,
            tipo.ControlaCustoEVenda, projeto.ContaId, conta?.Nome ?? string.Empty, projeto.GerenteResponsavelId,
            principal?.Nome ?? string.Empty, gerentes, projeto.CodigoProposta,
            arquivo is null ? null : new ArquivoPropostaDto(arquivo.Nome, arquivo.ContentType, arquivo.Tamanho),
            custo, venda, impostos, margem, projeto.Ativo, PodeEditarCadastro: tenantContext.Perfil == PerfilUsuario.Administrador);
    }

    public async Task<ArquivoPropostaDto> EnviarPropostaAsync(
        Guid projetoId, string nomeArquivo, byte[] conteudo, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoGerenciavelAsync(projetoId, cancellationToken);
        var existente = await arquivoPropostaRepository.GetDoProjetoAsync(projeto.Id, cancellationToken);

        ArquivoProposta arquivo;

        if (existente is null)
        {
            arquivo = ArquivoProposta.Create(projeto.OrganizacaoId, projeto.Id, nomeArquivo, conteudo);
            await arquivoPropostaRepository.AddAsync(arquivo, cancellationToken);
        }
        else
        {
            existente.Substituir(nomeArquivo, conteudo);
            await arquivoPropostaRepository.UpdateAsync(existente, cancellationToken);
            arquivo = existente;
        }

        await unitOfWork.SalvarAsync(cancellationToken);

        return new ArquivoPropostaDto(arquivo.Nome, arquivo.ContentType, arquivo.Tamanho);
    }

    public async Task<ArquivoPropostaConteudoDto> ObterPropostaAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoGerenciavelAsync(projetoId, cancellationToken);
        var arquivo = await arquivoPropostaRepository.GetDoProjetoAsync(projeto.Id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Este projeto não tem proposta anexada.");

        return new ArquivoPropostaConteudoDto(arquivo.Nome, arquivo.ContentType, arquivo.Conteudo);
    }

    public async Task RemoverPropostaAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoGerenciavelAsync(projetoId, cancellationToken);
        var arquivo = await arquivoPropostaRepository.GetDoProjetoAsync(projeto.Id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Este projeto não tem proposta anexada.");

        await arquivoPropostaRepository.RemoveAsync(arquivo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);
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

    /// <summary>Administrador gerencia qualquer projeto da organização; Gestor, somente os projetos em que é um dos gerentes.</summary>
    private async Task<Projeto> ObterProjetoGerenciavelAsync(Guid projetoId, CancellationToken cancellationToken)
    {
        var projeto = await ObterProjetoDoTenantAsync(projetoId, cancellationToken);

        var podeGerenciar = tenantContext.Perfil switch
        {
            PerfilUsuario.Administrador => true,
            PerfilUsuario.Gestor => tenantContext.ParceiroId is { } parceiroId
                && (projeto.GerenteResponsavelId == parceiroId
                    || await projetoGerenteRepository.ParceiroEhGerenteAsync(projeto.Id, parceiroId, cancellationToken)),
            _ => false,
        };

        if (!podeGerenciar)
            throw new AcessoNegadoException("Você só pode gerenciar a equipe dos projetos em que é gerente.");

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

    private async Task<ProjetoDto> MontarDtoAsync(Projeto projeto, CancellationToken cancellationToken)
    {
        var tipo = await tipoDeProjetoRepository.GetByIdAsync(projeto.TipoDeProjetoId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Tipo de projeto não encontrado.");
        var metadados = await arquivoPropostaRepository.ListarMetadadosAsync([projeto.Id], cancellationToken);

        return MontarDto(projeto, tipo, metadados.Count > 0);
    }

    private static ProjetoDto MontarDto(Projeto projeto, TipoDeProjeto tipo, bool temArquivo)
    {
        var (custo, venda, impostos, margem) = Valores(projeto, tipo);

        return new ProjetoDto(
            projeto.Id, projeto.OrganizacaoId, projeto.ContaId, projeto.CodigoProjeto, projeto.Nome, projeto.Descricao,
            projeto.GerenteResponsavelId, tipo.Id, tipo.Nome, tipo.Sigla, tipo.ControlaCustoEVenda, projeto.CodigoProposta,
            temArquivo, custo, venda, impostos, margem, projeto.Ativo);
    }

    private static (decimal? Custo, decimal? Venda, decimal? Impostos, decimal? Margem) Valores(Projeto projeto, TipoDeProjeto tipo)
        => tipo.ControlaCustoEVenda
            ? (projeto.CustoComercialPlanejado, projeto.ValorVenda, projeto.Impostos, projeto.MargemPlanejada)
            : (null, null, null, null);

    private async Task<IReadOnlyList<GerenteDoProjetoDto>> MontarGerentesAsync(Projeto projeto, TipoDeProjeto tipo, CancellationToken cancellationToken)
    {
        var gerentes = await projetoGerenteRepository.ListarDoProjetoAsync(projeto.Id, cancellationToken);
        var resultado = new List<GerenteDoProjetoDto>();

        foreach (var gerente in gerentes)
        {
            var tipoGerente = await tipoGerenteRepository.GetByIdAsync(gerente.TipoGerenteId, cancellationToken);
            var parceiro = await parceiroRepository.GetMembroAsync(gerente.ParceiroId, cancellationToken);
            var obrigatorio = tipo.Gerentes.Any(g => g.TipoGerenteId == gerente.TipoGerenteId && g.Obrigatorio);

            resultado.Add(new GerenteDoProjetoDto(
                gerente.TipoGerenteId, tipoGerente?.Nome ?? string.Empty, gerente.ParceiroId, parceiro?.Nome ?? string.Empty, obrigatorio));
        }

        return resultado;
    }

    private async Task GarantirCodigoDisponivelAsync(string codigoProjeto, Guid? projetoId, CancellationToken cancellationToken)
    {
        if (await projetoRepository.ExisteComCodigoAsync(codigoProjeto, projetoId, cancellationToken))
            throw new CampoInvalidoException("CodigoProjeto", "Já existe um projeto com este código nesta organização.");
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

    private async Task<TipoDeProjeto> ObterTipoAtivoAsync(Guid tipoId, CancellationToken cancellationToken)
    {
        var tipo = await tipoDeProjetoRepository.GetByIdAsync(tipoId, cancellationToken)
            ?? throw new CampoInvalidoException("TipoDeProjetoId", "Tipo de projeto não encontrado.");

        if (!tipo.Ativo)
            throw new CampoInvalidoException("TipoDeProjetoId", "Este tipo de projeto está inativo.");

        return tipo;
    }

    private async Task<TipoDeProjeto> ObterTipoParaProjetoAsync(Guid tipoId, Projeto projeto, CancellationToken cancellationToken)
    {
        if (tipoId == projeto.TipoDeProjetoId)
            return await tipoDeProjetoRepository.GetByIdAsync(tipoId, cancellationToken)
                ?? throw new CampoInvalidoException("TipoDeProjetoId", "Tipo de projeto não encontrado.");

        return await ObterTipoAtivoAsync(tipoId, cancellationToken);
    }

    /// <param name="projetoExistente">
    /// Na edição, o gerente que o projeto já tem pode ser mantido mesmo inativo; só novas escolhas precisam estar ativas.
    /// </param>
    private async Task<GerentesValidados> ValidarGerentesAsync(
        TipoDeProjeto tipo, IReadOnlyList<GerenteDoProjetoInput>? informados, Guid organizacaoId, CancellationToken cancellationToken,
        Projeto? projetoExistente = null)
    {
        var itens = informados ?? [];

        if (itens.Count == 0)
            throw new CampoInvalidoException("Gerentes", "Informe ao menos um gerente.");

        if (itens.Select(i => i.TipoGerenteId).Distinct().Count() != itens.Count)
            throw new CampoInvalidoException("Gerentes", "Há tipos de gerente repetidos.");

        foreach (var item in itens)
        {
            if (!tipo.ExigeTipoDeGerente(item.TipoGerenteId))
                throw new CampoInvalidoException("Gerentes", "Há um tipo de gerente que não pertence ao tipo de projeto escolhido.");
        }

        foreach (var obrigatorio in tipo.Gerentes.Where(g => g.Obrigatorio))
        {
            if (itens.All(i => i.TipoGerenteId != obrigatorio.TipoGerenteId))
            {
                var tipoGerente = await tipoGerenteRepository.GetByIdAsync(obrigatorio.TipoGerenteId, cancellationToken);
                throw new CampoInvalidoException("Gerentes", $"Informe o gerente do tipo {tipoGerente?.Nome ?? "obrigatório"}.");
            }
        }

        IReadOnlyList<ProjetoGerente> atuais = projetoExistente is null
            ? []
            : await projetoGerenteRepository.ListarDoProjetoAsync(projetoExistente.Id, cancellationToken);

        bool EhGerenteAtual(GerenteDoProjetoInput item) => atuais.Count > 0
            ? atuais.Any(a => a.TipoGerenteId == item.TipoGerenteId && a.ParceiroId == item.ParceiroId)
            // Projeto sem a lista por tipo: o gerente principal gravado conta como atual.
            : projetoExistente is not null && projetoExistente.GerenteResponsavelId == item.ParceiroId;

        var validados = new List<(Guid TipoGerenteId, Parceiro Parceiro)>();

        foreach (var item in itens)
        {
            var gerente = await ObterGerenteValidoAsync(item.ParceiroId, organizacaoId, cancellationToken, podeEstarInativo: EhGerenteAtual(item));
            validados.Add((item.TipoGerenteId, gerente));
        }

        var obrigatorios = tipo.Gerentes.Where(g => g.Obrigatorio).Select(g => g.TipoGerenteId).ToList();
        var principal = validados.FirstOrDefault(v => obrigatorios.Contains(v.TipoGerenteId)).Parceiro ?? validados[0].Parceiro;

        return new GerentesValidados(validados, principal.Id);
    }

    private async Task SincronizarGerentesAsync(Projeto projeto, GerentesValidados gerentes, CancellationToken cancellationToken)
    {
        var atuais = await projetoGerenteRepository.ListarDoProjetoAsync(projeto.Id, cancellationToken);

        foreach (var atual in atuais)
        {
            var novo = gerentes.Itens.FirstOrDefault(i => i.TipoGerenteId == atual.TipoGerenteId);

            if (novo.Parceiro is null)
                await projetoGerenteRepository.RemoveAsync(atual, cancellationToken);
            else if (atual.ParceiroId != novo.Parceiro.Id)
                atual.TrocarParceiro(novo.Parceiro.Id);
        }

        foreach (var (tipoGerenteId, parceiro) in gerentes.Itens.Where(i => atuais.All(a => a.TipoGerenteId != i.TipoGerenteId)))
            await projetoGerenteRepository.AddAsync(ProjetoGerente.Create(projeto.OrganizacaoId, projeto.Id, tipoGerenteId, parceiro.Id), cancellationToken);
    }

    private async Task<Parceiro> ObterGerenteValidoAsync(
        Guid parceiroId, Guid organizacaoIdDoProjeto, CancellationToken cancellationToken, bool podeEstarInativo = false)
    {
        var gerente = await parceiroRepository.GetByIdAsync(parceiroId, cancellationToken)
            ?? throw new DomainException("Gerente responsável não encontrado nesta organização.");

        if (gerente.OrganizacaoId != organizacaoIdDoProjeto)
            throw new DomainException("O gerente responsável deve pertencer à mesma organização do projeto.");

        if (!gerente.EhGerente)
            throw new DomainException("O responsável pelo projeto deve ser um membro com função de Gerente de Projetos.");

        if (!gerente.Ativo && !podeEstarInativo)
            throw new CampoInvalidoException("Gerentes", "O gerente escolhido está inativo na organização. Escolha um membro ativo.");

        return gerente;
    }

    private async Task<Organizacao> ObterOrganizacaoDaContaAsync(Conta conta, CancellationToken cancellationToken)
        => await organizacaoRepository.GetByIdAsync(conta.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização da conta não encontrada.");

    private sealed record GerentesValidados(IReadOnlyList<(Guid TipoGerenteId, Parceiro Parceiro)> Itens, Guid Principal);
}
