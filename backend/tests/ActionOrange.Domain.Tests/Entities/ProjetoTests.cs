using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class ProjetoTests
{
    private static Projeto CriarProjeto() => Projeto.Create(
        Guid.NewGuid(), Guid.NewGuid(), "P001", "Projeto X", "Descrição", Guid.NewGuid(), Guid.NewGuid(), null, true, 1000m, 2000m, 10m);

    [Fact]
    public void Create_ShouldCalculateImpostosEMargemPlanejada()
    {
        var projeto = Projeto.Create(
            organizacaoId: Guid.NewGuid(),
            contaId: Guid.NewGuid(),
            codigoProjeto: "PBSAFRA001",
            nome: "Projeto Safra",
            descricao: "Implantação ERP",
            gerenteResponsavelId: Guid.NewGuid(),
            tipoDeProjetoId: Guid.NewGuid(),
            codigoProposta: null,
            controlaCustoEVenda: true,
            custoComercialPlanejado: 50_000m,
            valorVenda: 100_000m,
            percentualImpostoOrganizacao: 10m);

        Assert.Equal(10_000m, projeto.Impostos);
        Assert.Equal(40_000m, projeto.MargemPlanejada);
    }

    [Fact]
    public void Create_WithoutGerenteResponsavel_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => Projeto.Create(
            organizacaoId: Guid.NewGuid(),
            contaId: Guid.NewGuid(),
            codigoProjeto: "PBSAFRA001",
            nome: "Projeto Safra",
            descricao: "Implantação ERP",
            gerenteResponsavelId: Guid.Empty,
            tipoDeProjetoId: Guid.NewGuid(),
            codigoProposta: null,
            controlaCustoEVenda: true,
            custoComercialPlanejado: 10_000m,
            valorVenda: 20_000m,
            percentualImpostoOrganizacao: 5m));
    }

    [Fact]
    public void Create_SemOrganizacao_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => Projeto.Create(
            Guid.Empty, Guid.NewGuid(), "P001", "Projeto X", "Descrição", Guid.NewGuid(), Guid.NewGuid(), null, true, 1000m, 2000m, 10m));
    }

    [Fact]
    public void Create_SemTipoDeProjeto_ShouldThrowCampoInvalido()
    {
        var excecao = Assert.Throws<CampoInvalidoException>(() => Projeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), "P001", "Projeto X", "Descrição", Guid.NewGuid(), Guid.Empty, null, true, 1000m, 2000m, 10m));

        Assert.Equal("TipoDeProjetoId", excecao.Campo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("COM ESPACO")]
    [InlineData("SIMBOLO#")]
    [InlineData("CODIGO-MUITO-LONGO-DEMAIS-1")]
    public void Create_ComCodigoInvalido_ShouldThrowCampoInvalido(string codigo)
    {
        var excecao = Assert.Throws<CampoInvalidoException>(() => Projeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), codigo, "Projeto X", "Descrição", Guid.NewGuid(), Guid.NewGuid(), null, true, 1000m, 2000m, 10m));

        Assert.Equal("CodigoProjeto", excecao.Campo);
    }

    [Fact]
    public void Create_ComCodigoLivre_ShouldAceitarLetrasNumerosEHifen()
    {
        var projeto = Projeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ALFA-2026", "Projeto X", "Descrição", Guid.NewGuid(), Guid.NewGuid(), null, true, 1000m, 2000m, 10m);

        Assert.Equal("ALFA-2026", projeto.CodigoProjeto);
    }

    [Fact]
    public void Create_TipoSemControleDeCustoEVenda_ShouldManterValoresVazios()
    {
        var projeto = Projeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), "AMS-1", "Projeto X", "Descrição", Guid.NewGuid(), Guid.NewGuid(), null, false, 1000m, 2000m, 10m);

        Assert.Null(projeto.CustoComercialPlanejado);
        Assert.Null(projeto.ValorVenda);
        Assert.Null(projeto.Impostos);
        Assert.Null(projeto.MargemPlanejada);
    }

    [Theory]
    [InlineData(null, 100)]
    [InlineData(100, null)]
    [InlineData(-1, 100)]
    public void Create_TipoComControleDeCustoEVendaSemValoresValidos_ShouldThrowCampoInvalido(int? custo, int? venda)
    {
        Assert.Throws<CampoInvalidoException>(() => Projeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), "PF00001", "Projeto X", "Descrição", Guid.NewGuid(), Guid.NewGuid(), null, true, custo, venda, 10m));
    }

    [Fact]
    public void Create_ComCodigoDePropostaLongo_ShouldThrowCampoInvalido()
    {
        var excecao = Assert.Throws<CampoInvalidoException>(() => Projeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), "PF00001", "Projeto X", "Descrição", Guid.NewGuid(), Guid.NewGuid(), new string('A', 31), true, 1m, 2m, 10m));

        Assert.Equal("CodigoProposta", excecao.Campo);
    }

    [Fact]
    public void Create_ShouldStartAtivo()
    {
        var projeto = CriarProjeto();

        Assert.True(projeto.Ativo);
    }

    [Fact]
    public void Inativar_ShouldSetAtivoToFalse()
    {
        var projeto = CriarProjeto();

        projeto.Inativar();

        Assert.False(projeto.Ativo);
    }

    [Fact]
    public void Update_ShouldRecalcularImpostosEMargem()
    {
        var projeto = CriarProjeto();

        projeto.Update("P002", "Projeto Y", "Nova descrição", Guid.NewGuid(), Guid.NewGuid(), "PROP-9", true, 5000m, 10_000m, 20m);

        Assert.Equal("P002", projeto.CodigoProjeto);
        Assert.Equal("PROP-9", projeto.CodigoProposta);
        Assert.Equal(2_000m, projeto.Impostos);
        Assert.Equal(3_000m, projeto.MargemPlanejada);
    }

    [Fact]
    public void Update_TipoSemControleDeCustoEVenda_ShouldPreservarValoresGravados()
    {
        var projeto = CriarProjeto();

        projeto.Update("P001", "Projeto X", "Descrição", Guid.NewGuid(), Guid.NewGuid(), null, false, null, null, 10m);

        Assert.Equal(1000m, projeto.CustoComercialPlanejado);
        Assert.Equal(2000m, projeto.ValorVenda);
    }
}
