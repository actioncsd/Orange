using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class PlataformaServiceTests
{
    private readonly Mock<IPlataformaRepository> _plataformaRepositoryMock = new();
    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private PlataformaService CriarService() => new(_plataformaRepositoryMock.Object, _organizacaoRepositoryMock.Object, _unitOfWorkMock.Object);

    private Organizacao ConfigurarOrganizacao(bool ativa = true)
    {
        var organizacao = Organizacao.Restore(
            Guid.NewGuid(), Cnpj.Create("11444777000161"),
            EnderecoContato.Create("Org", "Org Ltda", "Rua X", "Centro", "Sao Paulo", "01000000", "SP", "o@o.com", "11987654321"), 10m, ativa);

        _organizacaoRepositoryMock.Setup(r => r.GetByIdAsync(organizacao.Id, It.IsAny<CancellationToken>())).ReturnsAsync(organizacao);
        _plataformaRepositoryMock.Setup(r => r.ObterOrganizacaoAsync(organizacao.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ResumoOrganizacaoPlataforma(
                organizacao.Id, organizacao.Nome, organizacao.RazaoSocial, organizacao.Cnpj.Value, organizacao.Email.Value,
                organizacao.Telefone.Value, organizacao.Cidade, organizacao.Uf, organizacao.Ativo, 4, 1, 2, null));

        return organizacao;
    }

    [Fact]
    public async Task SuspenderAsync_OrganizacaoAtiva_ShouldSuspenderESalvar()
    {
        var organizacao = ConfigurarOrganizacao();

        var dto = await CriarService().SuspenderAsync(organizacao.Id);

        Assert.False(organizacao.Ativo);
        Assert.False(dto.Ativo);
        Assert.Equal(4, dto.MembrosAtivos);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SuspenderAsync_OrganizacaoJaSuspensa_ShouldThrowDomainExceptionSemSalvar()
    {
        var organizacao = ConfigurarOrganizacao(ativa: false);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().SuspenderAsync(organizacao.Id));

        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReativarAsync_OrganizacaoSuspensa_ShouldReativar()
    {
        var organizacao = ConfigurarOrganizacao(ativa: false);

        var dto = await CriarService().ReativarAsync(organizacao.Id);

        Assert.True(organizacao.Ativo);
        Assert.True(dto.Ativo);
    }

    [Fact]
    public async Task ReativarAsync_OrganizacaoAtiva_ShouldThrowDomainException()
    {
        var organizacao = ConfigurarOrganizacao();

        await Assert.ThrowsAsync<DomainException>(() => CriarService().ReativarAsync(organizacao.Id));
    }

    [Fact]
    public async Task ObterOrganizacaoAsync_Inexistente_ShouldThrowRecursoNaoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(() => CriarService().ObterOrganizacaoAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(() => CriarService().SuspenderAsync(Guid.NewGuid()));
    }
}
