using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class ParceiroTests
{
    private static Parceiro CriarParceiro() => Parceiro.Create(
        Guid.NewGuid(), "Fulano", "111.444.777-35", TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 50m);

    [Fact]
    public void Create_ShouldStartAtivo()
    {
        var parceiro = CriarParceiro();

        Assert.True(parceiro.Ativo);
    }

    [Fact]
    public void Inativar_ShouldSetAtivoToFalse()
    {
        var parceiro = CriarParceiro();

        parceiro.Inativar();

        Assert.False(parceiro.Ativo);
    }

    [Fact]
    public void AtualizarCondicoes_WithValidData_ShouldChangeConditionsButKeepIdentity()
    {
        var parceiro = CriarParceiro();

        parceiro.AtualizarCondicoes(PerfilUsuario.Gestor, FuncaoParceiro.Qa, TipoContratoParceiro.Estagiario6Horas, 30m);

        Assert.Equal("Fulano", parceiro.Nome);
        Assert.Equal(PerfilUsuario.Gestor, parceiro.Perfil);
        Assert.Equal(FuncaoParceiro.Qa, parceiro.Funcao);
        Assert.Equal(TipoContratoParceiro.Estagiario6Horas, parceiro.TipoContrato);
        Assert.Equal(30m, parceiro.CustoHora);
    }

    [Fact]
    public void AtualizarCondicoes_ComCustoNegativoOuPerfilInvalido_ShouldThrowDomainException()
    {
        var parceiro = CriarParceiro();

        Assert.Throws<ActionOrange.Domain.Exceptions.DomainException>(() =>
            parceiro.AtualizarCondicoes(PerfilUsuario.Colaborador, FuncaoParceiro.Qa, TipoContratoParceiro.CltPj8Horas, -1m));
        Assert.Throws<ActionOrange.Domain.Exceptions.DomainException>(() =>
            parceiro.AtualizarCondicoes((PerfilUsuario)99, FuncaoParceiro.Qa, TipoContratoParceiro.CltPj8Horas, 10m));
    }

    [Fact]
    public void EhAdministradorAtivo_ShouldExigirAcessoPerfilEStatusAtivo()
    {
        var administrador = Parceiro.Create(
            Guid.NewGuid(), "Admin", cpf: null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Administrativo, 0m,
            PerfilUsuario.Administrador, Guid.NewGuid());
        var legadoComPerfilAdministrador = Parceiro.Create(
            Guid.NewGuid(), "Legado", cpf: null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Administrativo, 0m,
            PerfilUsuario.Administrador);

        Assert.True(administrador.EhAdministradorAtivo);
        Assert.False(legadoComPerfilAdministrador.EhAdministradorAtivo);

        administrador.Inativar();
        Assert.False(administrador.EhAdministradorAtivo);
    }

    [Fact]
    public void Create_SemPerfilInformado_ShouldSerColaboradorSemAcesso()
    {
        var parceiro = CriarParceiro();

        Assert.Equal(PerfilUsuario.Colaborador, parceiro.Perfil);
        Assert.Null(parceiro.UsuarioId);
    }

    [Fact]
    public void Create_ComoMembroSemCpf_ShouldSucceed()
    {
        var usuarioId = Guid.NewGuid();

        var membro = Parceiro.Create(
            Guid.NewGuid(), "Admin", cpf: null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Administrativo, 0m,
            PerfilUsuario.Administrador, usuarioId);

        Assert.Null(membro.Cpf);
        Assert.Equal(usuarioId, membro.UsuarioId);
        Assert.Equal(PerfilUsuario.Administrador, membro.Perfil);
    }

    [Fact]
    public void VincularUsuario_QuandoJaVinculadoAOutroUsuario_ShouldThrowDomainException()
    {
        var parceiro = CriarParceiro();
        parceiro.VincularUsuario(Guid.NewGuid());

        Assert.Throws<ActionOrange.Domain.Exceptions.DomainException>(() => parceiro.VincularUsuario(Guid.NewGuid()));
    }

    [Fact]
    public void VincularUsuario_ComMesmoUsuario_ShouldSerIdempotente()
    {
        var parceiro = CriarParceiro();
        var usuarioId = Guid.NewGuid();

        parceiro.VincularUsuario(usuarioId);
        parceiro.VincularUsuario(usuarioId);

        Assert.Equal(usuarioId, parceiro.UsuarioId);
    }

    [Fact]
    public void CriarAdministradorDaOrganizacao_ShouldCriarMembroAdministrativoComDadosDaIdentidade()
    {
        var organizacaoId = Guid.NewGuid();
        var usuario = Usuario.Create(new string('N', 60), "admin@action.com", "hash", "111.444.777-35");

        var membro = Parceiro.CriarAdministradorDaOrganizacao(organizacaoId, usuario);

        Assert.Equal(organizacaoId, membro.OrganizacaoId);
        Assert.Equal(usuario.Id, membro.UsuarioId);
        Assert.Equal(PerfilUsuario.Administrador, membro.Perfil);
        Assert.Equal(FuncaoParceiro.Administrativo, membro.Funcao);
        Assert.Equal(0m, membro.CustoHora);
        Assert.Equal(40, membro.Nome.Length);
        Assert.Equal(usuario.Cpf, membro.Cpf);
    }

    [Fact]
    public void AssumirPorConvite_ShouldVincularUsuarioEAplicarCondicoesDoConvite()
    {
        var legado = Parceiro.Create(Guid.NewGuid(), "Legado", "111.444.777-35", TipoContratoParceiro.ConsultorPontual, FuncaoParceiro.Qa, 30m);
        legado.Inativar();
        var usuario = Usuario.Create("Fulano", "fulano@action.com", "hash", "111.444.777-35");
        var condicoes = new ActionOrange.Domain.ValueObjects.CondicoesDoConvite(
            PerfilUsuario.Gestor, FuncaoParceiro.GerenteDeProjetos, TipoContratoParceiro.CltPj8Horas, 90m);

        legado.AssumirPorConvite(usuario, condicoes);

        Assert.Equal(usuario.Id, legado.UsuarioId);
        Assert.Equal("Fulano", legado.Nome);
        Assert.Equal(PerfilUsuario.Gestor, legado.Perfil);
        Assert.Equal(FuncaoParceiro.GerenteDeProjetos, legado.Funcao);
        Assert.Equal(90m, legado.CustoHora);
        Assert.True(legado.Ativo);
    }

    [Fact]
    public void AssumirPorConvite_ComCpfDiferenteDoCadastro_ShouldThrowDomainException()
    {
        var legado = Parceiro.Create(Guid.NewGuid(), "Legado", "111.444.777-35", TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Qa, 30m);
        var usuario = Usuario.Create("Outra pessoa", "outra@action.com", "hash", "529.982.247-25");
        var condicoes = new ActionOrange.Domain.ValueObjects.CondicoesDoConvite(
            PerfilUsuario.Colaborador, FuncaoParceiro.Qa, TipoContratoParceiro.CltPj8Horas, 30m);

        Assert.Throws<ActionOrange.Domain.Exceptions.DomainException>(() => legado.AssumirPorConvite(usuario, condicoes));
        Assert.Null(legado.UsuarioId);
    }
}
