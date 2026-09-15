using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class ConviteParceiroServiceTests
{
    private readonly Mock<IConviteParceiroRepository> _conviteRepositoryMock = new();
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IUsuarioRepository> _usuarioRepositoryMock = new();
    private readonly Mock<IPlanejamentoProjetoRepository> _planejamentoRepositoryMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<ISessaoAutenticada> _sessaoMock = new();
    private readonly Mock<ISecureTokenGenerator> _secureTokenGeneratorMock = new();
    private readonly Mock<IEmailSender> _emailSenderMock = new();
    private readonly Mock<IDateProvider> _dateProviderMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly FakeTenantContext _tenantContext = new();
    private static readonly DateTime Agora = new(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc);

    public ConviteParceiroServiceTests()
    {
        _dateProviderMock.Setup(d => d.AgoraUtc()).Returns(Agora);
        _secureTokenGeneratorMock.Setup(t => t.Gerar()).Returns("token-gerado");
    }

    private ConviteParceiroService CriarService() => new(
        _conviteRepositoryMock.Object, _projetoRepositoryMock.Object, _parceiroRepositoryMock.Object,
        _usuarioRepositoryMock.Object, _organizacaoRepositoryMock.Object, _planejamentoRepositoryMock.Object,
        _passwordHasherMock.Object, _sessaoMock.Object, _secureTokenGeneratorMock.Object, _emailSenderMock.Object,
        _dateProviderMock.Object, _unitOfWorkMock.Object, _tenantContext,
        Options.Create(new ConviteParceiroOptions { ValidadeHoras = 48, UrlCadastro = "http://localhost:5173/cadastro-parceiro" }));

    private Projeto CriarProjeto(Guid organizacaoId) => Projeto.Create(
        organizacaoId, Guid.NewGuid(), "PRJ-2026", "Projeto Redesign Mobile", "Descrição", Guid.NewGuid(),
        TipoProjeto.Ams, 1000m, 2000m, 10m);

    [Fact]
    public async Task EnviarAsync_WithProjetoValido_ShouldCriarConviteEEnviarEmail()
    {
        var projeto = CriarProjeto(_tenantContext.OrganizacaoId);
        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("parceiro@empresa.com.br", It.IsAny<CancellationToken>())).ReturnsAsync((Usuario?)null);
        _conviteRepositoryMock.Setup(r => r.ExisteConvitePendenteAsync(projeto.Id, "parceiro@empresa.com.br", It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var resultado = await CriarService().EnviarAsync(new EnviarConviteParceiroCommand(projeto.Id, "parceiro@empresa.com.br"));

        Assert.Equal("Pendente", resultado.Status);
        Assert.Equal(projeto.Nome, resultado.ProjetoNome);
        _conviteRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ConviteParceiro>(), It.IsAny<CancellationToken>()), Times.Once);
        _emailSenderMock.Verify(e => e.SendAsync(It.Is<EmailMessage>(m => m.Destinatario == "parceiro@empresa.com.br"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnviarAsync_WhenUsuarioJaExisteComEmail_ShouldThrowDomainException()
    {
        var projeto = CriarProjeto(_tenantContext.OrganizacaoId);
        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("existente@empresa.com.br", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Usuario.Create("Existente", "existente@empresa.com.br", "hash"));

        await Assert.ThrowsAsync<DomainException>(() =>
            CriarService().EnviarAsync(new EnviarConviteParceiroCommand(projeto.Id, "existente@empresa.com.br")));
    }

    [Fact]
    public async Task EnviarAsync_WhenJaExisteConvitePendente_ShouldThrowDomainException()
    {
        var projeto = CriarProjeto(_tenantContext.OrganizacaoId);
        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("parceiro@empresa.com.br", It.IsAny<CancellationToken>())).ReturnsAsync((Usuario?)null);
        _conviteRepositoryMock.Setup(r => r.ExisteConvitePendenteAsync(projeto.Id, "parceiro@empresa.com.br", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<DomainException>(() =>
            CriarService().EnviarAsync(new EnviarConviteParceiroCommand(projeto.Id, "parceiro@empresa.com.br")));
    }

    [Fact]
    public async Task ValidarTokenAsync_WhenConviteExpirado_ShouldThrowDomainException()
    {
        var projeto = CriarProjeto(_tenantContext.OrganizacaoId);
        var convite = ConviteParceiro.Create(projeto.OrganizacaoId, projeto.Id, "parceiro@empresa.com.br", "token-x", Agora.AddHours(-49), TimeSpan.FromHours(48));

        _conviteRepositoryMock.Setup(r => r.GetByTokenAsync("token-x", It.IsAny<CancellationToken>())).ReturnsAsync(convite);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().ValidarTokenAsync("token-x"));
    }

    [Fact]
    public async Task AceitarAsync_WithDadosValidos_ShouldCriarParceiroUsuarioEPlanejamentoEConcluirConvite()
    {
        var projeto = CriarProjeto(Guid.NewGuid());
        var convite = ConviteParceiro.Create(projeto.OrganizacaoId, projeto.Id, "parceiro@empresa.com.br", "token-x", Agora, TimeSpan.FromHours(48));

        _conviteRepositoryMock.Setup(r => r.GetByTokenAsync("token-x", It.IsAny<CancellationToken>())).ReturnsAsync(convite);
        _projetoRepositoryMock.Setup(r => r.GetByIdParaConviteAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("parceiro@empresa.com.br", It.IsAny<CancellationToken>())).ReturnsAsync((Usuario?)null);
        _passwordHasherMock.Setup(p => p.Hash("SenhaForte123")).Returns("hash-senha");
        _organizacaoRepositoryMock.Setup(r => r.ListarPorIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var comando = new AceitarConviteParceiroCommand(
            "token-x", "Fulano da Silva", "111.444.777-35", TipoContratoParceiro.CltPj8Horas, "SenhaForte123", "SenhaForte123");

        var resultado = await CriarService().AceitarAsync(comando);

        Assert.Equal("Colaborador", resultado.Usuario.Perfil);
        Assert.Equal(projeto.OrganizacaoId, resultado.Usuario.OrganizacaoId);
        _sessaoMock.Verify(s => s.EntrarAsync(
            It.IsAny<Usuario>(), It.Is<Parceiro?>(p => p != null && p.OrganizacaoId == projeto.OrganizacaoId), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
        _parceiroRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Parceiro>(), It.IsAny<CancellationToken>()), Times.Once);
        _usuarioRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Once);
        _planejamentoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<PlanejamentoProjeto>(), It.IsAny<CancellationToken>()), Times.Once);
        _conviteRepositoryMock.Verify(r => r.UpdateAsync(It.Is<ConviteParceiro>(c => c.Status == StatusConvite.CadastroConcluido), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AceitarAsync_WithSenhasDiferentes_ShouldThrowDomainException()
    {
        var comando = new AceitarConviteParceiroCommand(
            "token-x", "Fulano", "111.444.777-35", TipoContratoParceiro.CltPj8Horas, "SenhaForte123", "SenhaDiferente456");

        await Assert.ThrowsAsync<DomainException>(() => CriarService().AceitarAsync(comando));
    }

    [Fact]
    public async Task AceitarAsync_QuandoCpfJaCadastrado_ShouldThrowDomainExceptionSemPersistir()
    {
        var projeto = CriarProjeto(Guid.NewGuid());
        var convite = ConviteParceiro.Create(projeto.OrganizacaoId, projeto.Id, "parceiro@empresa.com.br", "token-x", Agora, TimeSpan.FromHours(48));

        _conviteRepositoryMock.Setup(r => r.GetByTokenAsync("token-x", It.IsAny<CancellationToken>())).ReturnsAsync(convite);
        _projetoRepositoryMock.Setup(r => r.GetByIdParaConviteAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _parceiroRepositoryMock.Setup(r => r.ExisteComCpfAsync(projeto.OrganizacaoId, "111.444.777-35", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().AceitarAsync(new AceitarConviteParceiroCommand(
            "token-x", "Fulano", "111.444.777-35", TipoContratoParceiro.CltPj8Horas, "SenhaForte123", "SenhaForte123")));

        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(StatusConvite.Pendente, convite.Status);
    }

    [Fact]
    public async Task AceitarAsync_NuncaUsaFuncaoCustoOuPerfilDefinidosPeloConvidado()
    {
        var projeto = CriarProjeto(Guid.NewGuid());
        var convite = ConviteParceiro.Create(projeto.OrganizacaoId, projeto.Id, "gerente@empresa.com.br", "token-x", Agora, TimeSpan.FromHours(48));

        _conviteRepositoryMock.Setup(r => r.GetByTokenAsync("token-x", It.IsAny<CancellationToken>())).ReturnsAsync(convite);
        _projetoRepositoryMock.Setup(r => r.GetByIdParaConviteAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _passwordHasherMock.Setup(p => p.Hash(It.IsAny<string>())).Returns("hash-senha");
        _organizacaoRepositoryMock.Setup(r => r.ListarPorIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        Parceiro? parceiroCriado = null;
        Usuario? usuarioCriado = null;
        _parceiroRepositoryMock.Setup(r => r.AddAsync(It.IsAny<Parceiro>(), It.IsAny<CancellationToken>()))
            .Callback<Parceiro, CancellationToken>((p, _) => parceiroCriado = p);
        _usuarioRepositoryMock.Setup(r => r.AddAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()))
            .Callback<Usuario, CancellationToken>((u, _) => usuarioCriado = u);

        await CriarService().AceitarAsync(new AceitarConviteParceiroCommand(
            "token-x", "Fulano", "111.444.777-35", TipoContratoParceiro.CltPj8Horas, "SenhaForte123", "SenhaForte123"));

        Assert.NotNull(parceiroCriado);
        Assert.NotNull(usuarioCriado);
        Assert.Equal(FuncaoParceiro.Desenvolvedor, parceiroCriado!.Funcao);
        Assert.Equal(0m, parceiroCriado.CustoHora);
        Assert.Equal(PerfilUsuario.Colaborador, parceiroCriado.Perfil);
        Assert.Equal(usuarioCriado!.Id, parceiroCriado.UsuarioId);
        Assert.Equal("111.444.777-35", usuarioCriado.Cpf!.Value);
        Assert.Equal(projeto.OrganizacaoId, usuarioCriado.UltimaOrganizacaoId);
    }
}
