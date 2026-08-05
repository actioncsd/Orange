using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class ProjetoTests
{
    private static Projeto CriarProjeto() => Projeto.Create(
        Guid.NewGuid(), Guid.NewGuid(), "P001", "Projeto X", "Descrição", Guid.NewGuid(), TipoProjeto.Ams, 1000m, 2000m, 10m);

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
            tipoProjeto: TipoProjeto.ProjetoFechado,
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
            tipoProjeto: TipoProjeto.Ams,
            custoComercialPlanejado: 10_000m,
            valorVenda: 20_000m,
            percentualImpostoOrganizacao: 5m));
    }

    [Fact]
    public void Create_SemOrganizacao_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => Projeto.Create(
            Guid.Empty, Guid.NewGuid(), "P001", "Projeto X", "Descrição", Guid.NewGuid(), TipoProjeto.Ams, 1000m, 2000m, 10m));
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

        projeto.Update("P002", "Projeto Y", "Nova descrição", Guid.NewGuid(), TipoProjeto.ProjetoFechado, 5000m, 10_000m, 20m);

        Assert.Equal("P002", projeto.CodigoProjeto);
        Assert.Equal(2_000m, projeto.Impostos);
        Assert.Equal(3_000m, projeto.MargemPlanejada);
    }
}
