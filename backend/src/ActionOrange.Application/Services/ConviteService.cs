using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Application.Templates;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace ActionOrange.Application.Services;

public class ConviteService(
    IConviteRepository conviteRepository,
    IOrganizacaoRepository organizacaoRepository,
    IProjetoRepository projetoRepository,
    IProjetoGerenteRepository projetoGerenteRepository,
    IParceiroRepository parceiroRepository,
    IUsuarioRepository usuarioRepository,
    IPlanejamentoProjetoRepository planejamentoRepository,
    IPasswordHasher passwordHasher,
    ISessaoAutenticada sessao,
    ISecureTokenGenerator secureTokenGenerator,
    IEmailSender emailSender,
    IDateProvider dateProvider,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IOptions<ConviteOptions> opcoes) : IConviteService
{
    public async Task<ResultadoEnvioConviteDto> EnviarAsync(EnviarConviteCommand comando, CancellationToken cancellationToken = default)
    {
        var email = Email.Create(comando.Email).Value;
        var condicoes = new CondicoesDoConvite(
            comando.Perfil, comando.Funcao, comando.TipoContrato, comando.CustoHora,
            comando.ProjetoId, comando.HorasPlanejadas, comando.CustoHoraEspecifico, comando.ParceiroExistenteId);

        var projeto = await ObterProjetoAutorizadoParaConviteAsync(condicoes, cancellationToken);

        if (condicoes.ParceiroExistenteId is { } parceiroExistenteId)
        {
            var legado = await parceiroRepository.GetByIdAsync(parceiroExistenteId, cancellationToken)
                ?? throw new DomainException("Parceiro não encontrado.");

            if (legado.UsuarioId is not null)
                throw new DomainException("Este parceiro já possui acesso.");
        }

        var usuario = await usuarioRepository.GetByEmailAsync(email, cancellationToken);
        var membro = usuario is null ? null : await parceiroRepository.GetByUsuarioIdAsync(usuario.Id, cancellationToken);

        if (membro is not null)
            return await AlocarMembroExistenteAsync(membro, projeto, condicoes, cancellationToken);

        if (await conviteRepository.ExistePendenteAsync(email, condicoes.ProjetoId, cancellationToken))
            throw new DomainException("Já existe um convite pendente para este e-mail. Use a opção de reenviar.");

        var organizacao = await ObterOrganizacaoAtivaAsync(cancellationToken);
        var agora = dateProvider.AgoraUtc();
        var token = secureTokenGenerator.Gerar();
        var convite = Convite.Create(organizacao.Id, email, condicoes, ObterUsuarioIdDaSessao(), token, agora, Validade());

        await conviteRepository.AddAsync(convite, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);
        await EnviarEmailAsync(convite, token, organizacao, projeto, cancellationToken);

        return new ResultadoEnvioConviteDto(false, $"Convite enviado para {email}.", MontarDto(convite, projeto, agora));
    }

    public async Task<ConviteDto> ReenviarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (convite, projeto) = await ObterConviteGerenciavelAsync(id, cancellationToken);
        var organizacao = await ObterOrganizacaoAtivaAsync(cancellationToken);

        var agora = dateProvider.AgoraUtc();
        var token = secureTokenGenerator.Gerar();
        convite.Reenviar(token, agora, Validade());

        await conviteRepository.UpdateAsync(convite, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);
        await EnviarEmailAsync(convite, token, organizacao, projeto, cancellationToken);

        return MontarDto(convite, projeto, agora);
    }

    public async Task<ConviteDto> CancelarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (convite, projeto) = await ObterConviteGerenciavelAsync(id, cancellationToken);

        convite.Cancelar();

        await conviteRepository.UpdateAsync(convite, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return MontarDto(convite, projeto, dateProvider.AgoraUtc());
    }

    public async Task<IReadOnlyList<ConviteDto>> ListAsync(BuscarConvitesQuery query, CancellationToken cancellationToken = default)
    {
        var projetos = (await projetoRepository.SearchAsync(new FiltroProjeto(null, null, null), cancellationToken))
            .ToDictionary(p => p.Id);

        // Gestor só enxerga convites dos projetos que gerencia.
        var idsGerenciados = EhGestor
            ? (await projetoGerenteRepository.ListarProjetosDoGerenteAsync(tenantContext.ParceiroId ?? Guid.Empty, cancellationToken)).ToHashSet()
            : null;
        var projetosDoGestor = idsGerenciados is null
            ? null
            : projetos.Values.Where(p => idsGerenciados.Contains(p.Id) || p.GerenteResponsavelId == tenantContext.ParceiroId).Select(p => p.Id).ToList();

        var filtro = new FiltroConvite(query.ProjetoId, projetosDoGestor, query.ApenasPendentes ? StatusConvite.Pendente : null);
        var convites = await conviteRepository.SearchAsync(filtro, cancellationToken);
        var agora = dateProvider.AgoraUtc();

        return convites
            .Select(c => MontarDto(c, c.ProjetoId is { } projetoId ? projetos.GetValueOrDefault(projetoId) : null, agora))
            .ToList();
    }

    public async Task<ConviteParaAceiteDto> ObterParaAceiteAsync(string token, CancellationToken cancellationToken = default)
    {
        var (convite, organizacao, projeto) = await ObterConviteParaAceiteAsync(token, cancellationToken);
        var contaExistente = await usuarioRepository.GetByEmailAsync(convite.Email.Value, cancellationToken) is not null;

        return new ConviteParaAceiteDto(
            convite.Email.Value, organizacao.Nome, projeto?.Id, projeto?.Nome, projeto?.CodigoProjeto,
            convite.Perfil.ToString(), convite.Funcao.ToString(), convite.TipoContrato.ToString(), convite.DataExpiracao, contaExistente);
    }

    public async Task<SessaoDto> AceitarComNovaContaAsync(
        string token, AceitarConviteComNovaContaCommand comando, CancellationToken cancellationToken = default)
    {
        if (comando.Senha != comando.ConfirmarSenha)
            throw new DomainException("As senhas informadas não coincidem.");

        var (convite, organizacao, projeto) = await ObterConviteParaAceiteAsync(token, cancellationToken);

        if (await usuarioRepository.GetByEmailAsync(convite.Email.Value, cancellationToken) is not null)
            throw new DomainException("Já existe uma conta com este e-mail. Entre com sua senha para aceitar o convite.");

        if (await usuarioRepository.ExisteComCpfAsync(comando.Cpf, cancellationToken))
            throw new DomainException("Já existe uma conta cadastrada com este CPF.");

        var usuario = Usuario.Create(comando.Nome, convite.Email.Value, passwordHasher.Hash(comando.Senha), comando.Cpf);
        await usuarioRepository.AddAsync(usuario, cancellationToken);

        var membro = await ObterOuCriarMembroAsync(convite, usuario, cancellationToken);

        return await ConcluirAceiteAsync(convite, organizacao, projeto, usuario, membro, cancellationToken);
    }

    public async Task<SessaoDto> AceitarComContaExistenteAsync(
        string token, AceitarConviteComContaExistenteCommand comando, CancellationToken cancellationToken = default)
    {
        var (convite, organizacao, projeto) = await ObterConviteParaAceiteAsync(token, cancellationToken);

        var usuario = await usuarioRepository.GetByEmailAsync(convite.Email.Value, cancellationToken)
            ?? throw new DomainException("Não há conta com este e-mail. Crie sua conta para aceitar o convite.");

        if (!usuario.Ativo || !passwordHasher.Verify(comando.Senha, usuario.SenhaHash))
            throw new DomainException("Senha inválida.");

        var membroAtual = await parceiroRepository.GetMembroDoUsuarioNaOrganizacaoAsync(organizacao.Id, usuario.Id, cancellationToken);

        if (membroAtual is { Ativo: false })
            throw new DomainException("Seu acesso a esta organização está inativo. Fale com o administrador.");

        var membro = membroAtual ?? await ObterOuCriarMembroAsync(convite, usuario, cancellationToken);

        await usuarioRepository.UpdateAsync(usuario, cancellationToken);
        return await ConcluirAceiteAsync(convite, organizacao, projeto, usuario, membro, cancellationToken);
    }

    private bool EhGestor => tenantContext.Perfil == PerfilUsuario.Gestor;

    private async Task<bool> EhGerenteDoProjetoAsync(Projeto projeto, CancellationToken cancellationToken)
        => tenantContext.ParceiroId is { } parceiroId
            && (projeto.GerenteResponsavelId == parceiroId
                || await projetoGerenteRepository.ParceiroEhGerenteAsync(projeto.Id, parceiroId, cancellationToken));

    private async Task<Projeto?> ObterProjetoAutorizadoParaConviteAsync(CondicoesDoConvite condicoes, CancellationToken cancellationToken)
    {
        Projeto? projeto = null;

        if (condicoes.ProjetoId is { } projetoId)
        {
            projeto = await projetoRepository.GetByIdAsync(projetoId, cancellationToken)
                ?? throw new DomainException("Projeto não encontrado.");

            if (!projeto.Ativo)
                throw new DomainException("Não é possível convidar para um projeto inativo.");
        }

        if (!EhGestor)
            return projeto;

        // Gestor monta só a equipe dos próprios projetos e não concede perfis de gestão.
        if (projeto is null || !await EhGerenteDoProjetoAsync(projeto, cancellationToken))
            throw new AcessoNegadoException("Gestores só podem convidar para projetos que gerenciam.");

        if (condicoes.Perfil != PerfilUsuario.Colaborador)
            throw new AcessoNegadoException("Gestores só podem convidar com o perfil Colaborador.");

        if (condicoes.ParceiroExistenteId is not null)
            throw new AcessoNegadoException("Somente administradores podem dar acesso a parceiros já cadastrados.");

        return projeto;
    }

    private async Task<ResultadoEnvioConviteDto> AlocarMembroExistenteAsync(
        Parceiro membro, Projeto? projeto, CondicoesDoConvite condicoes, CancellationToken cancellationToken)
    {
        if (!membro.Ativo)
            throw new DomainException("O acesso desta pessoa à organização está inativo. Reative-o antes de convidar.");

        if (projeto is null)
            throw new DomainException("Esta pessoa já é membro da organização.");

        var alocacaoAtiva = await planejamentoRepository.GetDoParceiroNoProjetoAsync(membro.OrganizacaoId, projeto.Id, membro.Id, cancellationToken);
        if (alocacaoAtiva is { Ativo: true })
            throw new DomainException("Esta pessoa já está alocada neste projeto.");

        await GarantirAlocacaoAsync(membro, projeto, condicoes.HorasPlanejadas!.Value, condicoes.CustoHoraEspecifico, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return new ResultadoEnvioConviteDto(true, $"{membro.Nome} já é membro da organização e foi alocado no projeto.", null);
    }

    private async Task<(Convite Convite, Organizacao Organizacao, Projeto? Projeto)> ObterConviteParaAceiteAsync(
        string token, CancellationToken cancellationToken)
    {
        var convite = await conviteRepository.GetByTokenAsync(token, cancellationToken)
            ?? throw new DomainException("Convite inválido ou não encontrado.");

        convite.GarantirPodeSerAceito(dateProvider.AgoraUtc());

        var organizacao = await organizacaoRepository.GetByIdAsync(convite.OrganizacaoId, cancellationToken);
        if (organizacao is not { Ativo: true })
            throw new DomainException("A organização deste convite não está disponível.");

        if (convite.ProjetoId is not { } projetoId)
            return (convite, organizacao, null);

        var projeto = await projetoRepository.GetByIdIgnorandoTenantAsync(projetoId, cancellationToken);
        if (projeto is null || projeto.OrganizacaoId != convite.OrganizacaoId || !projeto.Ativo)
            throw new DomainException("O projeto deste convite não está mais disponível.");

        return (convite, organizacao, projeto);
    }

    /// <summary>
    /// Reaproveita o parceiro legado indicado no convite, ou um parceiro sem acesso com o mesmo CPF na organização,
    /// para não duplicar a pessoa e manter o histórico. Sem legado, cria o membro com as condições do convite.
    /// </summary>
    private async Task<Parceiro> ObterOuCriarMembroAsync(Convite convite, Usuario usuario, CancellationToken cancellationToken)
    {
        Parceiro? legado = null;

        if (convite.ParceiroExistenteId is { } parceiroExistenteId)
        {
            legado = await parceiroRepository.GetByIdNaOrganizacaoAsync(convite.OrganizacaoId, parceiroExistenteId, cancellationToken)
                ?? throw new DomainException("O parceiro indicado no convite não existe mais.");
        }
        else if (usuario.Cpf is not null)
        {
            legado = await parceiroRepository.GetByCpfNaOrganizacaoAsync(convite.OrganizacaoId, usuario.Cpf.Value, cancellationToken);
        }

        if (legado is not null)
        {
            if (legado.UsuarioId is not null && legado.UsuarioId != usuario.Id)
                throw new DomainException("Já existe outra pessoa com este CPF nesta organização.");

            legado.AssumirPorConvite(usuario, convite.Condicoes);
            await parceiroRepository.UpdateAsync(legado, cancellationToken);
            return legado;
        }

        var membro = Parceiro.CriarMembroConvidado(convite.OrganizacaoId, usuario, convite.Condicoes);
        await parceiroRepository.AddAsync(membro, cancellationToken);
        return membro;
    }

    private async Task<SessaoDto> ConcluirAceiteAsync(
        Convite convite, Organizacao organizacao, Projeto? projeto, Usuario usuario, Parceiro membro, CancellationToken cancellationToken)
    {
        if (projeto is not null)
            await GarantirAlocacaoAsync(membro, projeto, convite.HorasPlanejadas!.Value, convite.CustoHoraEspecifico, cancellationToken);

        convite.Aceitar(usuario.Id, membro.Id, dateProvider.AgoraUtc());
        usuario.RegistrarAcesso(organizacao.Id);

        await conviteRepository.UpdateAsync(convite, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        // O convidado sai do aceite com a sessão aberta na organização do convite.
        await sessao.EntrarAsync(usuario, membro, cancellationToken);

        var vinculos = (await parceiroRepository.ListarVinculosAtivosDoUsuarioAsync(usuario.Id, cancellationToken)).ToList();
        if (vinculos.All(v => v.Id != membro.Id))
            vinculos.Add(membro);

        var organizacoes = await organizacaoRepository.ListarPorIdsAsync(
            vinculos.Select(v => v.OrganizacaoId).Distinct().ToList(), cancellationToken);

        return SessaoDto.De(usuario, membro, vinculos, organizacoes);
    }

    private async Task GarantirAlocacaoAsync(
        Parceiro membro, Projeto projeto, int horasPlanejadas, decimal? custoHoraEspecifico, CancellationToken cancellationToken)
    {
        var alocacao = await planejamentoRepository.GetDoParceiroNoProjetoAsync(membro.OrganizacaoId, projeto.Id, membro.Id, cancellationToken);

        if (alocacao is null)
        {
            await planejamentoRepository.AddAsync(
                PlanejamentoProjeto.Create(membro.OrganizacaoId, projeto.Id, membro.Id, horasPlanejadas, membro.CustoHora, custoHoraEspecifico),
                cancellationToken);
            return;
        }

        if (alocacao.Ativo)
            return;

        alocacao.Atualizar(horasPlanejadas, custoHoraEspecifico, membro.CustoHora);
        alocacao.Ativar();
        await planejamentoRepository.UpdateAsync(alocacao, cancellationToken);
    }

    private async Task<(Convite Convite, Projeto? Projeto)> ObterConviteGerenciavelAsync(Guid id, CancellationToken cancellationToken)
    {
        var convite = await conviteRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException("Convite não encontrado.");

        var projeto = convite.ProjetoId is { } projetoId ? await projetoRepository.GetByIdAsync(projetoId, cancellationToken) : null;

        if (EhGestor && (projeto is null || !await EhGerenteDoProjetoAsync(projeto, cancellationToken)))
            throw new AcessoNegadoException("Gestores só podem gerenciar convites dos projetos que gerenciam.");

        return (convite, projeto);
    }

    private async Task<Organizacao> ObterOrganizacaoAtivaAsync(CancellationToken cancellationToken)
        => await organizacaoRepository.GetByIdAsync(tenantContext.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

    private Guid ObterUsuarioIdDaSessao() => tenantContext.UsuarioId ?? throw new DomainException("Sessão não encontrada.");

    private async Task EnviarEmailAsync(Convite convite, string token, Organizacao organizacao, Projeto? projeto, CancellationToken cancellationToken)
    {
        var link = $"{opcoes.Value.UrlCadastro.TrimEnd('/')}?token={Uri.EscapeDataString(token)}";
        var assunto = ConviteEmailTemplate.MontarAssunto(organizacao.Nome, projeto?.Nome);
        var corpo = ConviteEmailTemplate.MontarCorpoHtml(
            organizacao.Nome, projeto?.Nome, projeto?.CodigoProjeto, convite.Perfil.ToString(), link, opcoes.Value.ValidadeHoras);

        await emailSender.SendAsync(new EmailMessage(convite.Email.Value, assunto, corpo), cancellationToken);
    }

    private TimeSpan Validade() => TimeSpan.FromHours(opcoes.Value.ValidadeHoras);

    private static ConviteDto MontarDto(Convite convite, Projeto? projeto, DateTime agora) => new(
        convite.Id, convite.Email.Value, convite.Perfil.ToString(), convite.Funcao.ToString(), convite.TipoContrato.ToString(),
        convite.CustoHora, convite.ProjetoId, projeto?.Nome, projeto?.CodigoProjeto, convite.HorasPlanejadas, convite.CustoHoraEspecifico,
        convite.EstaExpirado(agora) ? "Expirado" : convite.Status.ToString(), convite.DataEnvio, convite.DataExpiracao);
}
