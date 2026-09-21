using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class ConviteTests
{
    private static readonly DateTime Agora = new(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Validade = TimeSpan.FromHours(48);

    private static CondicoesDoConvite CondicoesDeProjeto(Guid? projetoId = null, int? horas = 80) => new(
        PerfilUsuario.Colaborador, FuncaoParceiro.Qa, TipoContratoParceiro.Estagiario6Horas, 45m, projetoId ?? Guid.NewGuid(), horas, 60m);

    private static Convite CriarConvite(CondicoesDoConvite? condicoes = null) => Convite.Create(
        Guid.NewGuid(), " Pessoa@Empresa.com.br ", condicoes ?? CondicoesDeProjeto(), Guid.NewGuid(), "token-inicial", Agora, Validade);

    [Fact]
    public void Create_ShouldGuardarCondicoesDeQuemConvidaEApenasOHashDoToken()
    {
        var convite = CriarConvite();

        Assert.Equal(StatusConvite.Pendente, convite.Status);
        Assert.Equal("pessoa@empresa.com.br", convite.Email.Value);
        Assert.Equal(PerfilUsuario.Colaborador, convite.Perfil);
        Assert.Equal(FuncaoParceiro.Qa, convite.Funcao);
        Assert.Equal(45m, convite.CustoHora);
        Assert.Equal(80, convite.HorasPlanejadas);
        Assert.Equal(Agora.Add(Validade), convite.DataExpiracao);
        Assert.Equal(Convite.CalcularHashDoToken("token-inicial"), convite.TokenHash);
        Assert.DoesNotContain("token-inicial", convite.TokenHash);
        Assert.Equal(64, convite.TokenHash.Length);
    }

    [Fact]
    public void Create_SemProjeto_ShouldIgnorarDadosDeAlocacao()
    {
        var convite = CriarConvite(new CondicoesDoConvite(
            PerfilUsuario.Administrador, FuncaoParceiro.Administrativo, TipoContratoParceiro.CltPj8Horas, 0m, null, 100, 10m));

        Assert.Null(convite.ProjetoId);
        Assert.Null(convite.HorasPlanejadas);
        Assert.Null(convite.CustoHoraEspecifico);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void Create_ComProjetoSemHorasPlanejadas_ShouldThrowDomainException(int? horas)
    {
        Assert.Throws<DomainException>(() => CriarConvite(CondicoesDeProjeto(horas: horas)));
    }

    [Fact]
    public void Create_ComCustoNegativo_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => CriarConvite(CondicoesDeProjeto() with { CustoHora = -1 }));
    }

    [Fact]
    public void Create_ComPerfilInexistente_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => CriarConvite(CondicoesDeProjeto() with { Perfil = (PerfilUsuario)99 }));
    }

    [Fact]
    public void Aceitar_DentroDaValidade_ShouldRegistrarUsuarioEMembro()
    {
        var convite = CriarConvite();
        var usuarioId = Guid.NewGuid();
        var parceiroId = Guid.NewGuid();

        convite.Aceitar(usuarioId, parceiroId, Agora.AddHours(10));

        Assert.Equal(StatusConvite.Aceito, convite.Status);
        Assert.Equal(usuarioId, convite.UsuarioId);
        Assert.Equal(parceiroId, convite.ParceiroId);
    }

    [Fact]
    public void Aceitar_DepoisDaExpiracao_ShouldThrowDomainException()
    {
        var convite = CriarConvite();

        Assert.True(convite.EstaExpirado(Agora.AddHours(49)));
        Assert.Throws<DomainException>(() => convite.Aceitar(Guid.NewGuid(), Guid.NewGuid(), Agora.AddHours(49)));
    }

    [Fact]
    public void Aceitar_DuasVezes_ShouldThrowDomainException()
    {
        var convite = CriarConvite();
        convite.Aceitar(Guid.NewGuid(), Guid.NewGuid(), Agora);

        Assert.Throws<DomainException>(() => convite.Aceitar(Guid.NewGuid(), Guid.NewGuid(), Agora));
    }

    [Fact]
    public void Cancelar_ShouldImpedirAceiteEReenvio()
    {
        var convite = CriarConvite();

        convite.Cancelar();

        Assert.Equal(StatusConvite.Cancelado, convite.Status);
        Assert.Throws<DomainException>(() => convite.GarantirPodeSerAceito(Agora));
        Assert.Throws<DomainException>(() => convite.Reenviar("novo", Agora, Validade));
    }

    [Fact]
    public void Cancelar_QuandoJaAceito_ShouldThrowDomainException()
    {
        var convite = CriarConvite();
        convite.Aceitar(Guid.NewGuid(), Guid.NewGuid(), Agora);

        Assert.Throws<DomainException>(convite.Cancelar);
    }

    [Fact]
    public void Reenviar_ShouldTrocarTokenERenovarValidade()
    {
        var convite = CriarConvite();
        var hashAnterior = convite.TokenHash;

        convite.Reenviar("token-novo", Agora.AddHours(60), Validade);

        Assert.NotEqual(hashAnterior, convite.TokenHash);
        Assert.Equal(Convite.CalcularHashDoToken("token-novo"), convite.TokenHash);
        Assert.False(convite.EstaExpirado(Agora.AddHours(61)));
    }
}
