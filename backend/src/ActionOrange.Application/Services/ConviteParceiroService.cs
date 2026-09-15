using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Application.Templates;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace ActionOrange.Application.Services;

public class ConviteParceiroService(
    IConviteParceiroRepository conviteRepository,
    IProjetoRepository projetoRepository,
    IParceiroRepository parceiroRepository,
    IUsuarioRepository usuarioRepository,
    IOrganizacaoRepository organizacaoRepository,
    IPlanejamentoProjetoRepository planejamentoRepository,
    IPasswordHasher passwordHasher,
    ISessaoAutenticada sessao,
    ISecureTokenGenerator secureTokenGenerator,
    IEmailSender emailSender,
    IDateProvider dateProvider,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IOptions<ConviteParceiroOptions> opcoes) : IConviteParceiroService
{
    private const int DiasUteisPadraoPorMes = 22;
    private const int HorasPadraoConsultorPontual = 40;
    private const FuncaoParceiro FuncaoPadraoConvidado = FuncaoParceiro.Desenvolvedor;
    private const decimal CustoHoraPadraoConvidado = 0m;

    public async Task<ConviteParceiroDto> EnviarAsync(EnviarConviteParceiroCommand comando, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoDoTenantAsync(comando.ProjetoId, cancellationToken);
        var email = comando.Email.Trim().ToLowerInvariant();

        if (await usuarioRepository.GetByEmailAsync(email, cancellationToken) is not null)
            throw new DomainException("Já existe um usuário cadastrado com este e-mail.");

        if (await conviteRepository.ExisteConvitePendenteAsync(projeto.Id, email, cancellationToken))
            throw new DomainException("Já existe um convite pendente para este e-mail neste projeto. Utilize a opção de reenviar.");

        var agora = dateProvider.AgoraUtc();
        var convite = ConviteParceiro.Create(projeto.OrganizacaoId, projeto.Id, email, secureTokenGenerator.Gerar(), agora, Validade());

        await conviteRepository.AddAsync(convite, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);
        await EnviarEmailConviteAsync(convite, projeto, cancellationToken);

        return MontarDto(convite, projeto, agora);
    }

    public async Task<ConviteParceiroDto> ReenviarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var convite = await ObterConviteDoTenantAsync(id, cancellationToken);
        var projeto = await ObterProjetoDoTenantAsync(convite.ProjetoId, cancellationToken);

        var agora = dateProvider.AgoraUtc();
        convite.Reenviar(secureTokenGenerator.Gerar(), agora, Validade());

        await conviteRepository.UpdateAsync(convite, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);
        await EnviarEmailConviteAsync(convite, projeto, cancellationToken);

        return MontarDto(convite, projeto, agora);
    }

    public async Task<IReadOnlyList<ConviteParceiroDto>> ListAsync(BuscarConvitesQuery query, CancellationToken cancellationToken = default)
    {
        var convites = await conviteRepository.SearchAsync(new FiltroConvite(tenantContext.OrganizacaoId, query.ProjetoId), cancellationToken);

        var agora = dateProvider.AgoraUtc();
        var projetosEmCache = new Dictionary<Guid, Projeto>();
        var resultado = new List<ConviteParceiroDto>(convites.Count);

        foreach (var convite in convites)
        {
            if (!projetosEmCache.TryGetValue(convite.ProjetoId, out var projeto))
            {
                projeto = await ObterProjetoDoTenantAsync(convite.ProjetoId, cancellationToken);
                projetosEmCache[convite.ProjetoId] = projeto;
            }

            resultado.Add(MontarDto(convite, projeto, agora));
        }

        return resultado;
    }

    public async Task<ValidarConviteDto> ValidarTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var convite = await conviteRepository.GetByTokenAsync(token, cancellationToken)
            ?? throw new DomainException("Convite inválido ou não encontrado.");

        convite.GarantirElegivelParaCadastro(token, dateProvider.AgoraUtc());

        var projeto = await ObterProjetoDoConviteAsync(convite, cancellationToken);

        return new ValidarConviteDto(convite.Email.Value, projeto.Id, projeto.Nome, projeto.CodigoProjeto, convite.DataExpiracao);
    }

    public async Task<SessaoDto> AceitarAsync(AceitarConviteParceiroCommand comando, CancellationToken cancellationToken = default)
    {
        if (comando.Senha != comando.ConfirmarSenha)
            throw new DomainException("As senhas informadas não coincidem.");

        var convite = await conviteRepository.GetByTokenAsync(comando.Token, cancellationToken)
            ?? throw new DomainException("Convite inválido ou não encontrado.");

        convite.GarantirElegivelParaCadastro(comando.Token, dateProvider.AgoraUtc());

        var projeto = await ObterProjetoDoConviteAsync(convite, cancellationToken);

        if (await usuarioRepository.GetByEmailAsync(convite.Email.Value, cancellationToken) is not null)
            throw new DomainException("Já existe um usuário cadastrado com este e-mail.");

        if (await usuarioRepository.ExisteComCpfAsync(comando.Cpf, cancellationToken))
            throw new DomainException("Já existe um usuário cadastrado com este CPF.");

        if (await parceiroRepository.ExisteComCpfAsync(convite.OrganizacaoId, comando.Cpf, cancellationToken))
            throw new DomainException("Já existe um parceiro cadastrado com este CPF nesta organização.");

        var usuario = Usuario.Create(comando.Nome, convite.Email.Value, passwordHasher.Hash(comando.Senha), comando.Cpf);

        // Função, custo/hora e perfil não vêm do convidado: são definidos pela organização (o Administrador ajusta depois).
        var parceiro = Parceiro.Create(
            convite.OrganizacaoId, comando.Nome, comando.Cpf, comando.TipoContrato, FuncaoPadraoConvidado, CustoHoraPadraoConvidado,
            PerfilUsuario.Colaborador, usuario.Id);

        usuario.RegistrarAcesso(convite.OrganizacaoId);

        var planejamento = PlanejamentoProjeto.Create(
            convite.OrganizacaoId, projeto.Id, parceiro.Id, HorasPlanejadasIniciais(comando.TipoContrato), parceiro.CustoHora);

        convite.ConcluirCadastro(parceiro.Id);

        await parceiroRepository.AddAsync(parceiro, cancellationToken);
        await usuarioRepository.AddAsync(usuario, cancellationToken);
        await planejamentoRepository.AddAsync(planejamento, cancellationToken);
        await conviteRepository.UpdateAsync(convite, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        // O convidado já sai do aceite com a sessão aberta na organização do convite.
        await sessao.EntrarAsync(usuario, parceiro, cancellationToken);

        var organizacoes = await organizacaoRepository.ListarPorIdsAsync([convite.OrganizacaoId], cancellationToken);
        return SessaoDto.De(usuario, parceiro, [parceiro], organizacoes);
    }

    private async Task EnviarEmailConviteAsync(ConviteParceiro convite, Projeto projeto, CancellationToken cancellationToken)
    {
        var link = $"{opcoes.Value.UrlCadastro.TrimEnd('/')}?token={convite.Token}";
        var assunto = ConviteParceiroEmailTemplate.MontarAssunto(projeto.Nome);
        var corpo = ConviteParceiroEmailTemplate.MontarCorpoHtml(projeto.Nome, projeto.CodigoProjeto, link, opcoes.Value.ValidadeHoras);

        await emailSender.SendAsync(new EmailMessage(convite.Email.Value, assunto, corpo), cancellationToken);
    }

    private TimeSpan Validade() => TimeSpan.FromHours(opcoes.Value.ValidadeHoras);

    private static ConviteParceiroDto MontarDto(ConviteParceiro convite, Projeto projeto, DateTime agora) => new(
        convite.Id, projeto.Id, projeto.Nome, projeto.CodigoProjeto, convite.Email.Value,
        CalcularStatusExibicao(convite, agora), convite.DataEnvio, convite.DataExpiracao);

    private static string CalcularStatusExibicao(ConviteParceiro convite, DateTime agora) =>
        convite.Status == StatusConvite.CadastroConcluido ? "CadastroConcluido"
        : agora > convite.DataExpiracao ? "Expirado"
        : "Pendente";

    private static int HorasPlanejadasIniciais(TipoContratoParceiro tipoContrato) =>
        tipoContrato.CargaHorariaDiaria() is { } cargaDiaria ? cargaDiaria * DiasUteisPadraoPorMes : HorasPadraoConsultorPontual;

    private async Task<Projeto> ObterProjetoDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var projeto = await projetoRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Projeto com id '{id}' não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(projeto.OrganizacaoId);

        return projeto;
    }

    // Fluxo anônimo (validação/aceite por token): não há organização autenticada para filtrar.
    private async Task<Projeto> ObterProjetoDoConviteAsync(ConviteParceiro convite, CancellationToken cancellationToken)
        => await projetoRepository.GetByIdParaConviteAsync(convite.ProjetoId, cancellationToken)
            ?? throw new DomainException("Projeto do convite não encontrado.");

    private async Task<ConviteParceiro> ObterConviteDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var convite = await conviteRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Convite com id '{id}' não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(convite.OrganizacaoId);

        return convite;
    }
}
