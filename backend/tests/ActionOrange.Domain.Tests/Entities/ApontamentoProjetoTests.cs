using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class ApontamentoProjetoTests
{
    private static readonly DateOnly Hoje = new(2026, 8, 4);

    [Fact]
    public void Create_WithDataPassada_ShouldSucceed()
    {
        var apontamento = ApontamentoProjeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), Hoje.AddDays(-1), Guid.NewGuid(), "Desenvolvimento de tela", 4m, Hoje);

        Assert.Equal(4m, apontamento.HorasAlocadas);
    }

    [Fact]
    public void Create_WithDataFutura_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => ApontamentoProjeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), Hoje.AddDays(1), Guid.NewGuid(), "Desenvolvimento de tela", 4m, Hoje));
    }

    [Fact]
    public void Create_WithHorasZeradas_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => ApontamentoProjeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), Hoje, Guid.NewGuid(), "Desenvolvimento de tela", 0m, Hoje));
    }

    [Fact]
    public void Create_SemOrganizacao_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => ApontamentoProjeto.Create(
            Guid.Empty, Guid.NewGuid(), Hoje, Guid.NewGuid(), "Desenvolvimento de tela", 4m, Hoje));
    }
}
