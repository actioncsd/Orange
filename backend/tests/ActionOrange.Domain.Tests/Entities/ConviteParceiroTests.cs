using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class ConviteParceiroTests
{
    private static readonly DateTime Agora = new(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc);

    private static ConviteParceiro CriarConvite(DateTime? agora = null) => ConviteParceiro.Create(
        Guid.NewGuid(), Guid.NewGuid(), "parceiro@empresa.com.br", "token-inicial", agora ?? Agora, TimeSpan.FromHours(48));

    [Fact]
    public void Create_ShouldStartAsPendenteComExpiracaoCalculada()
    {
        var convite = CriarConvite();

        Assert.Equal(StatusConvite.Pendente, convite.Status);
        Assert.Equal(Agora.AddHours(48), convite.DataExpiracao);
        Assert.Null(convite.ParceiroId);
    }

    [Fact]
    public void GarantirElegivelParaCadastro_WithTokenValidoEDentroDaValidade_ShouldNotThrow()
    {
        var convite = CriarConvite();

        var exception = Record.Exception(() => convite.GarantirElegivelParaCadastro("token-inicial", Agora.AddHours(10)));

        Assert.Null(exception);
    }

    [Fact]
    public void GarantirElegivelParaCadastro_WithTokenInvalido_ShouldThrowDomainException()
    {
        var convite = CriarConvite();

        Assert.Throws<DomainException>(() => convite.GarantirElegivelParaCadastro("token-errado", Agora));
    }

    [Fact]
    public void GarantirElegivelParaCadastro_AfterExpiracao_ShouldThrowDomainException()
    {
        var convite = CriarConvite();

        Assert.Throws<DomainException>(() => convite.GarantirElegivelParaCadastro("token-inicial", Agora.AddHours(49)));
    }

    [Fact]
    public void GarantirElegivelParaCadastro_WhenJaConcluido_ShouldThrowDomainException()
    {
        var convite = CriarConvite();
        convite.ConcluirCadastro(Guid.NewGuid());

        Assert.Throws<DomainException>(() => convite.GarantirElegivelParaCadastro("token-inicial", Agora));
    }

    [Fact]
    public void ConcluirCadastro_ShouldSetParceiroIdEStatus()
    {
        var convite = CriarConvite();
        var parceiroId = Guid.NewGuid();

        convite.ConcluirCadastro(parceiroId);

        Assert.Equal(parceiroId, convite.ParceiroId);
        Assert.Equal(StatusConvite.CadastroConcluido, convite.Status);
    }

    [Fact]
    public void Reenviar_ShouldGerarNovoTokenENovaExpiracao()
    {
        var convite = CriarConvite();

        convite.Reenviar("token-novo", Agora.AddHours(5), TimeSpan.FromHours(48));

        Assert.Equal("token-novo", convite.Token);
        Assert.Equal(Agora.AddHours(5).AddHours(48), convite.DataExpiracao);
        Assert.Equal(StatusConvite.Pendente, convite.Status);
    }

    [Fact]
    public void Reenviar_WhenJaConcluido_ShouldThrowDomainException()
    {
        var convite = CriarConvite();
        convite.ConcluirCadastro(Guid.NewGuid());

        Assert.Throws<DomainException>(() => convite.Reenviar("token-novo", Agora, TimeSpan.FromHours(48)));
    }
}
