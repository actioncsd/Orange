using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class ConfiguracaoTests
{
    private static readonly Guid OrganizacaoId = Guid.NewGuid();

    private static TipoDeProjeto CriarTipo(string sigla = "pf", params (Guid, bool)[] gerentes)
        => TipoDeProjeto.Create(OrganizacaoId, "Projeto Fechado", sigla, true, gerentes.Length == 0 ? [(Guid.NewGuid(), true)] : gerentes);

    [Fact]
    public void TipoGerente_Create_ShouldNormalizarNomeEIniciarAtivo()
    {
        var tipo = TipoGerente.Create(OrganizacaoId, "  Gerente Técnico  ");

        Assert.Equal("Gerente Técnico", tipo.Nome);
        Assert.True(tipo.Ativo);
    }

    [Fact]
    public void TipoGerente_Create_SemNome_ShouldThrowCampoInvalido()
    {
        var excecao = Assert.Throws<CampoInvalidoException>(() => TipoGerente.Create(OrganizacaoId, " "));

        Assert.Equal("Nome", excecao.Campo);
    }

    [Fact]
    public void TipoGerente_Inativar_ShouldDesativar()
    {
        var tipo = TipoGerente.Create(OrganizacaoId, "Gerente");

        tipo.Inativar();

        Assert.False(tipo.Ativo);
    }

    [Fact]
    public void TipoDeProjeto_Create_ShouldSalvarSiglaEmMaiusculas()
    {
        var tipo = CriarTipo("pf");

        Assert.Equal("PF", tipo.Sigla);
        Assert.Equal("PF00001", tipo.FormatarCodigo(1));
    }

    [Theory]
    [InlineData("P")]
    [InlineData("PFPFP")]
    [InlineData("P1")]
    [InlineData("")]
    public void TipoDeProjeto_Create_ComSiglaInvalida_ShouldThrowCampoInvalido(string sigla)
    {
        var excecao = Assert.Throws<CampoInvalidoException>(() => CriarTipo(sigla));

        Assert.Equal("Sigla", excecao.Campo);
    }

    [Fact]
    public void TipoDeProjeto_Create_SemTiposDeGerente_ShouldThrowCampoInvalido()
    {
        var excecao = Assert.Throws<CampoInvalidoException>(() => TipoDeProjeto.Create(OrganizacaoId, "Projeto Fechado", "PF", true, []));

        Assert.Equal("Gerentes", excecao.Campo);
    }

    [Fact]
    public void TipoDeProjeto_Create_ComTiposDeGerenteRepetidos_ShouldThrowCampoInvalido()
    {
        var id = Guid.NewGuid();

        Assert.Throws<CampoInvalidoException>(() => TipoDeProjeto.Create(OrganizacaoId, "Projeto Fechado", "PF", true, [(id, true), (id, false)]));
    }

    [Fact]
    public void TipoDeProjeto_Atualizar_ComProjetos_NaoPermiteMudarASigla()
    {
        var tipo = CriarTipo("pf");
        var gerentes = tipo.Gerentes.Select(g => (g.TipoGerenteId, g.Obrigatorio)).ToList();

        var excecao = Assert.Throws<CampoInvalidoException>(() => tipo.Atualizar("Outro", "ZZ", true, possuiProjetos: true, gerentes));

        Assert.Equal("Sigla", excecao.Campo);
    }

    [Fact]
    public void TipoDeProjeto_Atualizar_ComProjetos_PermiteMudarNomeEGerentes()
    {
        var tipo = CriarTipo("pf");
        var novoTipoGerente = Guid.NewGuid();

        tipo.Atualizar("Outro Nome", "PF", false, possuiProjetos: true, [(novoTipoGerente, false)]);

        Assert.Equal("Outro Nome", tipo.Nome);
        Assert.False(tipo.ControlaCustoEVenda);
        Assert.Single(tipo.Gerentes);
        Assert.Equal(novoTipoGerente, tipo.Gerentes.Single().TipoGerenteId);
    }

    [Fact]
    public void TipoDeProjeto_RegistrarCodigoUsado_ShouldAvancarSomenteQuandoSegueOPadrao()
    {
        var tipo = CriarTipo("pf");

        tipo.RegistrarCodigoUsado("PF00005");
        tipo.RegistrarCodigoUsado("ALFA-2026");
        tipo.RegistrarCodigoUsado("PF00002");

        Assert.Equal(5, tipo.UltimoNumero);
    }

    [Theory]
    [InlineData("PF00001", true, 1)]
    [InlineData("PF0001", false, 0)]
    [InlineData("AM00001", false, 0)]
    [InlineData("PF0000A", false, 0)]
    public void TipoDeProjeto_TentarObterNumero_ShouldValidarOPadrao(string codigo, bool esperado, int numero)
    {
        var tipo = CriarTipo("pf");

        var resultado = tipo.TentarObterNumero(codigo, out var obtido);

        Assert.Equal(esperado, resultado);
        Assert.Equal(numero, obtido);
    }

    [Fact]
    public void ArquivoProposta_Create_ComFormatoAceito_ShouldDefinirContentType()
    {
        var arquivo = ArquivoProposta.Create(OrganizacaoId, Guid.NewGuid(), "proposta.DOCX", [1, 2]);

        Assert.Equal("proposta.DOCX", arquivo.Nome);
        Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", arquivo.ContentType);
        Assert.Equal(2, arquivo.Tamanho);
    }

    [Theory]
    [InlineData("proposta.exe")]
    [InlineData("proposta")]
    [InlineData("")]
    public void ArquivoProposta_Create_ComFormatoInvalido_ShouldThrowCampoInvalido(string nome)
    {
        var excecao = Assert.Throws<CampoInvalidoException>(() => ArquivoProposta.Create(OrganizacaoId, Guid.NewGuid(), nome, [1]));

        Assert.Equal("Arquivo", excecao.Campo);
    }

    [Fact]
    public void ArquivoProposta_Create_AcimaDoLimite_ShouldThrowCampoInvalido()
    {
        var conteudo = new byte[ArquivoProposta.TamanhoMaximoBytes + 1];

        Assert.Throws<CampoInvalidoException>(() => ArquivoProposta.Create(OrganizacaoId, Guid.NewGuid(), "proposta.pdf", conteudo));
    }

    [Fact]
    public void ArquivoProposta_Create_Vazio_ShouldThrowCampoInvalido()
    {
        Assert.Throws<CampoInvalidoException>(() => ArquivoProposta.Create(OrganizacaoId, Guid.NewGuid(), "proposta.pdf", []));
    }

    [Fact]
    public void ArquivoProposta_Create_ShouldRemoverCaminhoDoNome()
    {
        var arquivo = ArquivoProposta.Create(OrganizacaoId, Guid.NewGuid(), "C:\\pasta\\proposta.pdf", [1]);

        Assert.Equal("proposta.pdf", arquivo.Nome);
    }

    [Fact]
    public void ArquivoProposta_Substituir_ShouldTrocarConteudo()
    {
        var arquivo = ArquivoProposta.Create(OrganizacaoId, Guid.NewGuid(), "proposta.pdf", [1]);

        arquivo.Substituir("nova.xlsx", [1, 2, 3]);

        Assert.Equal("nova.xlsx", arquivo.Nome);
        Assert.Equal(3, arquivo.Tamanho);
    }

    [Fact]
    public void Organizacao_CriarSimplificada_ShouldUsarPadroes()
    {
        var organizacao = Organizacao.CriarSimplificada("11444777000161", "Action", "admin@action.com");

        Assert.Equal("Action", organizacao.RazaoSocial);
        Assert.Equal("admin@action.com", organizacao.Email.Value);
        Assert.Equal(0m, organizacao.PercentualImposto);
        Assert.Null(organizacao.Cep);
        Assert.Null(organizacao.Telefone);
    }

    [Fact]
    public void Organizacao_PreencherDadosOpcionais_ComPercentualInvalido_ShouldThrowDomainException()
    {
        var organizacao = Organizacao.CriarSimplificada("11444777000161", "Action", "admin@action.com");

        Assert.Throws<DomainException>(() => organizacao.PreencherDadosOpcionais(null, null, null, null, null, null, null, null, 120m));
    }
}
