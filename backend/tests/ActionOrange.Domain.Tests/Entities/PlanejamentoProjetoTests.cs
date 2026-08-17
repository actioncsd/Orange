using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class PlanejamentoProjetoTests
{
    private static PlanejamentoProjeto CriarVinculo(decimal? custoEspecifico = null) => PlanejamentoProjeto.Create(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), quantidadeHorasParceiro: 10, custoHoraCadastradoNoParceiro: 50m, custoEspecifico);

    [Fact]
    public void Create_ShouldStartAtivo()
    {
        Assert.True(CriarVinculo().Ativo);
    }

    [Fact]
    public void Inativar_ShouldRevogarAcessoSemApagarCusto()
    {
        var vinculo = CriarVinculo();

        vinculo.Inativar();

        Assert.False(vinculo.Ativo);
        Assert.Equal(500m, vinculo.CustoParceiroProjeto);
    }

    [Fact]
    public void Create_ComCustoEspecifico_DevePrevalecerSobreCustoDoParceiro()
    {
        var vinculo = CriarVinculo(custoEspecifico: 80m);

        Assert.Equal(800m, vinculo.CustoParceiroProjeto);
    }

    [Fact]
    public void Create_SemOrganizacao_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => PlanejamentoProjeto.Create(
            Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), 10, 50m));
    }
}
