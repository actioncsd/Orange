using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class ConviteServiceTests
{
    private readonly Mock<IConviteRepository> _conviteRepositoryMock = new();
    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<IProjetoGerenteRepository> _projetoGerenteRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IUsuarioRepository> _usuarioRepositoryMock = new();
    private readonly Mock<IPlanejamentoProjetoRepository> _planejamentoRepositoryMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<ISessaoAutenticada> _sessaoMock = new();
    private readonly Mock<ISecureTokenGenerator> _secureTokenGeneratorMock = new();
    private readonly Mock<IEmailSender> _emailSenderMock = new();
    private readonly Mock<IDateProvider> _dateProviderMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private static readonly DateTime Agora = new(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid OrganizacaoId = Guid.NewGuid();
    private FakeTenantContext _tenantContext = new(OrganizacaoId);
    private readonly Organizacao _organizacao;

    public ConviteServiceTests()
    {
        _organizacao = Organizacao.Restore(
            OrganizacaoId, Cnpj.Create("11444777000161"),
            EnderecoContato.Create("Org A", "Org A Ltda", "Rua X", "Centro", "Sao Paulo", "01000000", "SP", "a@a.com", "11987654321"), 10m);

        _dateProviderMock.Setup(d => d.AgoraUtc()).Returns(Agora);
        _secureTokenGeneratorMock.Setup(t => t.Gerar()).Returns("token-gerado");
        _organizacaoRepositoryMock.Setup(r => r.GetByIdAsync(OrganizacaoId, It.IsAny<CancellationToken>())).ReturnsAsync(_organizacao);
        _organizacaoRepositoryMock.Setup(r => r.ListarPorIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([_organizacao]);
        _parceiroRepositoryMock.Setup(r => r.ListarVinculosAtivosDoUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _passwordHasherMock.Setup(p => p.Hash(It.IsAny<string>())).Returns("hash-senha");
    }

    private ConviteService CriarService() => new(
        _conviteRepositoryMock.Object, _organizacaoRepositoryMock.Object, _projetoRepositoryMock.Object, _projetoGerenteRepositoryMock.Object,
        _parceiroRepositoryMock.Object, _usuarioRepositoryMock.Object, _planejamentoRepositoryMock.Object,
        _passwordHasherMock.Object, _sessaoMock.Object, _secureTokenGeneratorMock.Object, _emailSenderMock.Object,
        _dateProviderMock.Object, _unitOfWorkMock.Object, _tenantContext,
        Options.Create(new ConviteOptions { ValidadeHoras = 48, UrlCadastro = "http://localhost:5173/convite" }));

    private Projeto ConfigurarProjeto(Guid? gerenteId = null)
    {
        var projeto = Projeto.Create(
            OrganizacaoId, Guid.NewGuid(), "PRJ-2026", "Projeto Mobile", "Descrição", gerenteId ?? Guid.NewGuid(), Guid.NewGuid(), null, true, 1000m, 2000m, 10m);
        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _projetoRepositoryMock.Setup(r => r.GetByIdIgnorandoTenantAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        return projeto;
    }

    private static EnviarConviteCommand ComandoEnvio(Guid? projetoId, PerfilUsuario perfil = PerfilUsuario.Colaborador, string email = "pessoa@empresa.com.br") => new(
        email, perfil, FuncaoParceiro.Qa, TipoContratoParceiro.Estagiario6Horas, 45m, projetoId, projetoId is null ? null : 120, null);

    private Convite ConfigurarConvitePendente(Guid? projetoId, string token = "token-x")
    {
        var convite = Convite.Create(
            OrganizacaoId, "pessoa@empresa.com.br",
            new CondicoesDoConvite(PerfilUsuario.Gestor, FuncaoParceiro.GerenteDeProjetos, TipoContratoParceiro.CltPj8Horas, 95m, projetoId, projetoId is null ? null : 60),
            Guid.NewGuid(), token, Agora, TimeSpan.FromHours(48));
        _conviteRepositoryMock.Setup(r => r.GetByTokenAsync(token, It.IsAny<CancellationToken>())).ReturnsAsync(convite);
        return convite;
    }

    [Fact]
    public async Task EnviarAsync_ParaEmailNovo_ShouldCriarConviteComCondicoesDeQuemConvidaEEnviarEmail()
    {
        var projeto = ConfigurarProjeto();
        Convite? criado = null;
        _conviteRepositoryMock.Setup(r => r.AddAsync(It.IsAny<Convite>(), It.IsAny<CancellationToken>()))
            .Callback<Convite, CancellationToken>((c, _) => criado = c);

        var resultado = await CriarService().EnviarAsync(ComandoEnvio(projeto.Id));

        Assert.False(resultado.AlocadoDiretamente);
        Assert.NotNull(criado);
        Assert.Equal(FuncaoParceiro.Qa, criado!.Funcao);
        Assert.Equal(45m, criado.CustoHora);
        Assert.Equal(120, criado.HorasPlanejadas);
        Assert.Equal(_tenantContext.UsuarioId, criado.ConvidadoPorUsuarioId);
        Assert.Equal(Convite.CalcularHashDoToken("token-gerado"), criado.TokenHash);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
        _emailSenderMock.Verify(e => e.SendAsync(
            It.Is<EmailMessage>(m => m.Destinatario == "pessoa@empresa.com.br" && m.CorpoHtml.Contains("token=token-gerado")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnviarAsync_QuandoEmailJaEMembroAtivo_ShouldAlocarNoProjetoSemCriarConvite()
    {
        var projeto = ConfigurarProjeto();
        var usuario = Usuario.Create("Pessoa", "pessoa@empresa.com.br", "hash");
        var membro = Parceiro.Create(OrganizacaoId, "Pessoa", null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 50m, PerfilUsuario.Colaborador, usuario.Id);
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("pessoa@empresa.com.br", It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _parceiroRepositoryMock.Setup(r => r.GetByUsuarioIdAsync(usuario.Id, It.IsAny<CancellationToken>())).ReturnsAsync(membro);

        var resultado = await CriarService().EnviarAsync(ComandoEnvio(projeto.Id));

        Assert.True(resultado.AlocadoDiretamente);
        Assert.Null(resultado.Convite);
        _planejamentoRepositoryMock.Verify(r => r.AddAsync(
            It.Is<PlanejamentoProjeto>(p => p.ParceiroId == membro.Id && p.ProjetoId == projeto.Id && p.QuantidadeHorasParceiro == 120),
            It.IsAny<CancellationToken>()), Times.Once);
        _conviteRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Convite>(), It.IsAny<CancellationToken>()), Times.Never);
        _emailSenderMock.Verify(e => e.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EnviarAsync_QuandoMembroJaAlocadoNoProjeto_ShouldThrowDomainException()
    {
        var projeto = ConfigurarProjeto();
        var usuario = Usuario.Create("Pessoa", "pessoa@empresa.com.br", "hash");
        var membro = Parceiro.Create(OrganizacaoId, "Pessoa", null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 50m, PerfilUsuario.Colaborador, usuario.Id);
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("pessoa@empresa.com.br", It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _parceiroRepositoryMock.Setup(r => r.GetByUsuarioIdAsync(usuario.Id, It.IsAny<CancellationToken>())).ReturnsAsync(membro);
        _planejamentoRepositoryMock.Setup(r => r.GetDoParceiroNoProjetoAsync(OrganizacaoId, projeto.Id, membro.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlanejamentoProjeto.Create(OrganizacaoId, projeto.Id, membro.Id, 10, 50m));

        await Assert.ThrowsAsync<DomainException>(() => CriarService().EnviarAsync(ComandoEnvio(projeto.Id)));
    }

    [Fact]
    public async Task EnviarAsync_ComoGestorParaProjetoQueNaoGerencia_ShouldThrowAcessoNegado()
    {
        _tenantContext = new FakeTenantContext(OrganizacaoId, Guid.NewGuid(), PerfilUsuario.Gestor);
        var projeto = ConfigurarProjeto(gerenteId: Guid.NewGuid());

        await Assert.ThrowsAsync<AcessoNegadoException>(() => CriarService().EnviarAsync(ComandoEnvio(projeto.Id)));
        _conviteRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Convite>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EnviarAsync_ComoGestorComPerfilDeGestao_ShouldThrowAcessoNegado()
    {
        var gestorParceiroId = Guid.NewGuid();
        _tenantContext = new FakeTenantContext(OrganizacaoId, gestorParceiroId, PerfilUsuario.Gestor);
        var projeto = ConfigurarProjeto(gerenteId: gestorParceiroId);

        await Assert.ThrowsAsync<AcessoNegadoException>(() => CriarService().EnviarAsync(ComandoEnvio(projeto.Id, PerfilUsuario.Administrador)));
    }

    [Fact]
    public async Task EnviarAsync_ComoGestorSemProjeto_ShouldThrowAcessoNegado()
    {
        _tenantContext = new FakeTenantContext(OrganizacaoId, Guid.NewGuid(), PerfilUsuario.Gestor);

        await Assert.ThrowsAsync<AcessoNegadoException>(() => CriarService().EnviarAsync(ComandoEnvio(null)));
    }

    [Fact]
    public async Task EnviarAsync_ComoGestorNoProprioProjetoComColaborador_ShouldCriarConvite()
    {
        var gestorParceiroId = Guid.NewGuid();
        _tenantContext = new FakeTenantContext(OrganizacaoId, gestorParceiroId, PerfilUsuario.Gestor);
        var projeto = ConfigurarProjeto(gerenteId: gestorParceiroId);

        var resultado = await CriarService().EnviarAsync(ComandoEnvio(projeto.Id));

        Assert.NotNull(resultado.Convite);
    }

    [Fact]
    public async Task AceitarComNovaContaAsync_ShouldCriarUsuarioMembroComCondicoesEAlocacaoEAbrirSessao()
    {
        var projeto = ConfigurarProjeto();
        var convite = ConfigurarConvitePendente(projeto.Id);
        Parceiro? membroCriado = null;
        _parceiroRepositoryMock.Setup(r => r.AddAsync(It.IsAny<Parceiro>(), It.IsAny<CancellationToken>()))
            .Callback<Parceiro, CancellationToken>((p, _) => membroCriado = p);

        var sessao = await CriarService().AceitarComNovaContaAsync(
            "token-x", new AceitarConviteComNovaContaCommand("Fulano da Silva", "111.444.777-35", "SenhaForte123", "SenhaForte123"));

        Assert.NotNull(membroCriado);
        Assert.Equal(PerfilUsuario.Gestor, membroCriado!.Perfil);
        Assert.Equal(FuncaoParceiro.GerenteDeProjetos, membroCriado.Funcao);
        Assert.Equal(95m, membroCriado.CustoHora);
        Assert.Equal(StatusConvite.Aceito, convite.Status);
        Assert.Equal("Gestor", sessao.Usuario.Perfil);
        Assert.Equal(OrganizacaoId, sessao.Usuario.OrganizacaoId);
        _planejamentoRepositoryMock.Verify(r => r.AddAsync(
            It.Is<PlanejamentoProjeto>(p => p.ParceiroId == membroCriado.Id && p.QuantidadeHorasParceiro == 60), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
        _sessaoMock.Verify(s => s.EntrarAsync(It.IsAny<Usuario>(), membroCriado, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AceitarComNovaContaAsync_QuandoEmailJaTemConta_ShouldThrowSemPersistir()
    {
        ConfigurarConvitePendente(null);
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("pessoa@empresa.com.br", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Usuario.Create("Pessoa", "pessoa@empresa.com.br", "hash"));

        await Assert.ThrowsAsync<DomainException>(() => CriarService().AceitarComNovaContaAsync(
            "token-x", new AceitarConviteComNovaContaCommand("Fulano", "111.444.777-35", "SenhaForte123", "SenhaForte123")));

        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AceitarComNovaContaAsync_ComCpfDeParceiroLegadoSemAcesso_ShouldAssumirOParceiroSemDuplicar()
    {
        ConfigurarConvitePendente(null);
        var legado = Parceiro.Create(OrganizacaoId, "Legado", "111.444.777-35", TipoContratoParceiro.ConsultorPontual, FuncaoParceiro.Qa, 30m);
        _parceiroRepositoryMock.Setup(r => r.GetByCpfNaOrganizacaoAsync(OrganizacaoId, "111.444.777-35", It.IsAny<CancellationToken>())).ReturnsAsync(legado);

        await CriarService().AceitarComNovaContaAsync(
            "token-x", new AceitarConviteComNovaContaCommand("Fulano", "111.444.777-35", "SenhaForte123", "SenhaForte123"));

        Assert.NotNull(legado.UsuarioId);
        Assert.Equal(PerfilUsuario.Gestor, legado.Perfil);
        _parceiroRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Parceiro>(), It.IsAny<CancellationToken>()), Times.Never);
        _parceiroRepositoryMock.Verify(r => r.UpdateAsync(legado, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AceitarComContaExistenteAsync_ComSenhaCorreta_ShouldCriarVinculoNaNovaOrganizacao()
    {
        ConfigurarConvitePendente(null);
        var usuario = Usuario.Create("Pessoa", "pessoa@empresa.com.br", "hash-salvo");
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("pessoa@empresa.com.br", It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _passwordHasherMock.Setup(p => p.Verify("SenhaForte123", "hash-salvo")).Returns(true);

        var sessao = await CriarService().AceitarComContaExistenteAsync("token-x", new AceitarConviteComContaExistenteCommand("SenhaForte123"));

        Assert.Equal(usuario.Id, sessao.Usuario.Id);
        Assert.Equal(OrganizacaoId, usuario.UltimaOrganizacaoId);
        _parceiroRepositoryMock.Verify(r => r.AddAsync(It.Is<Parceiro>(p => p.UsuarioId == usuario.Id && p.OrganizacaoId == OrganizacaoId), It.IsAny<CancellationToken>()), Times.Once);
        _usuarioRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AceitarComContaExistenteAsync_ComSenhaErrada_ShouldThrowSemAceitar()
    {
        var convite = ConfigurarConvitePendente(null);
        var usuario = Usuario.Create("Pessoa", "pessoa@empresa.com.br", "hash-salvo");
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("pessoa@empresa.com.br", It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _passwordHasherMock.Setup(p => p.Verify("errada", "hash-salvo")).Returns(false);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().AceitarComContaExistenteAsync("token-x", new AceitarConviteComContaExistenteCommand("errada")));

        Assert.Equal(StatusConvite.Pendente, convite.Status);
        _sessaoMock.Verify(s => s.EntrarAsync(It.IsAny<Usuario>(), It.IsAny<Parceiro?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AceitarAsync_QuandoOrganizacaoSuspensa_ShouldThrowDomainException()
    {
        ConfigurarConvitePendente(null);
        _organizacao.Suspender();

        await Assert.ThrowsAsync<DomainException>(() => CriarService().AceitarComNovaContaAsync(
            "token-x", new AceitarConviteComNovaContaCommand("Fulano", "111.444.777-35", "SenhaForte123", "SenhaForte123")));
    }

    [Fact]
    public async Task ObterParaAceiteAsync_ShouldInformarSeOEmailJaTemConta()
    {
        var projeto = ConfigurarProjeto();
        ConfigurarConvitePendente(projeto.Id);
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("pessoa@empresa.com.br", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Usuario.Create("Pessoa", "pessoa@empresa.com.br", "hash"));

        var convite = await CriarService().ObterParaAceiteAsync("token-x");

        Assert.True(convite.ContaExistente);
        Assert.Equal("Org A", convite.OrganizacaoNome);
        Assert.Equal(projeto.Nome, convite.ProjetoNome);
        Assert.Equal("Gestor", convite.Perfil);
    }
}
