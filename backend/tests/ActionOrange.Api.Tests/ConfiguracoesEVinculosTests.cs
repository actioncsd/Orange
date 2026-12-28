using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class ConfiguracoesEVinculosTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private static object CadastroEssencial(string? cnpj = null, string? email = null) => new
    {
        cnpj = cnpj ?? TestAuthHelper.ProximoCnpj(),
        nome = "Empresa Simples",
        nomeAdministrador = "Dona da Empresa",
        emailAdministrador = email ?? TestAuthHelper.ProximoEmail(),
        senha = TestAuthHelper.Senha,
    };

    private static async Task<Guid> CriarTipoDeGerenteAsync(HttpClient admin, string nome)
    {
        var resposta = await admin.PostAsJsonAsync("/api/configuracoes/tipos-gerente", new { nome });
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> CriarTipoDeProjetoAsync(
        HttpClient admin, string nome, string sigla, bool controlaCustoEVenda, params (Guid TipoGerenteId, bool Obrigatorio)[] gerentes)
        => admin.PostAsJsonAsync("/api/configuracoes/tipos-projeto", new
        {
            nome,
            sigla,
            controlaCustoEVenda,
            gerentes = gerentes.Select(g => new { tipoGerenteId = g.TipoGerenteId, obrigatorio = g.Obrigatorio }).ToArray(),
        });

    private static async Task<Guid> IdAsync(HttpResponseMessage resposta)
    {
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static object NovoProjeto(Guid contaId, string codigo, Guid tipoDeProjetoId, object[] gerentes, decimal? custo = 1000, decimal? venda = 2000) => new
    {
        contaId,
        codigoProjeto = codigo,
        nome = "Projeto",
        descricao = "",
        tipoDeProjetoId,
        codigoProposta = "PROP-1",
        custoComercialPlanejado = custo,
        valorVenda = venda,
        gerentes,
    };

    [Fact]
    public async Task Cadastro_ComApenasOsDadosEssenciais_ShouldCriarContaEOrganizacao()
    {
        var client = factory.CreateClient();

        var resposta = await client.PostAsJsonAsync("/api/auth/cadastro", CadastroEssencial());
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.Equal("Empresa Simples", corpo.GetProperty("organizacao").GetProperty("nome").GetString());
        Assert.Equal(string.Empty, corpo.GetProperty("organizacao").GetProperty("cep").GetString());
        Assert.Equal(string.Empty, corpo.GetProperty("organizacao").GetProperty("telefone").GetString());
        Assert.Equal("Administrador", corpo.GetProperty("administrador").GetProperty("perfil").GetString());
    }

    [Fact]
    public async Task Cadastro_ComEmailJaCadastrado_ShouldDevolverErroNoCampoDoEmail()
    {
        var email = TestAuthHelper.ProximoEmail();
        (await factory.CreateClient().PostAsJsonAsync("/api/auth/cadastro", CadastroEssencial(email: email))).EnsureSuccessStatusCode();

        var resposta = await factory.CreateClient().PostAsJsonAsync("/api/auth/cadastro", CadastroEssencial(email: email));
        var problema = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True(problema.GetProperty("errors").TryGetProperty("EmailAdministrador", out _));
    }

    [Fact]
    public async Task Cadastro_ComCnpjJaCadastrado_ShouldDevolverErroNoCampoDoCnpj()
    {
        var cnpj = TestAuthHelper.ProximoCnpj();
        (await factory.CreateClient().PostAsJsonAsync("/api/auth/cadastro", CadastroEssencial(cnpj: cnpj))).EnsureSuccessStatusCode();

        var resposta = await factory.CreateClient().PostAsJsonAsync("/api/auth/cadastro", CadastroEssencial(cnpj: cnpj));
        var problema = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True(problema.GetProperty("errors").TryGetProperty("Cnpj", out _));
    }

    [Fact]
    public async Task Cadastro_SemSenhaOuNome_ShouldDevolverErrosPorCampo()
    {
        var resposta = await factory.CreateClient().PostAsJsonAsync("/api/auth/cadastro", new
        {
            cnpj = TestAuthHelper.ProximoCnpj(),
            nome = "",
            nomeAdministrador = "",
            emailAdministrador = "nao-e-email",
            senha = "123",
        });
        var erros = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True(erros.TryGetProperty("Nome", out _));
        Assert.True(erros.TryGetProperty("NomeAdministrador", out _));
        Assert.True(erros.TryGetProperty("EmailAdministrador", out _));
        Assert.True(erros.TryGetProperty("Senha", out _));
    }

    [Fact]
    public async Task TiposDeGerenteEDeProjeto_ShouldValidarUnicidadeERegrasDeUso()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var tipoGerente = await CriarTipoDeGerenteAsync(admin, "Gerente de Projeto");

        var nomeRepetido = await admin.PostAsJsonAsync("/api/configuracoes/tipos-gerente", new { nome = "gerente de projeto" });
        var semGerente = await CriarTipoDeProjetoAsync(admin, "Sem gerente", "SG", true);
        var tipoId = await IdAsync(await CriarTipoDeProjetoAsync(admin, "Projeto Fechado", "pf", true, (tipoGerente, true)));
        var siglaRepetida = await CriarTipoDeProjetoAsync(admin, "Outro", "PF", true, (tipoGerente, true));
        var detalhe = await admin.GetFromJsonAsync<JsonElement>($"/api/configuracoes/tipos-projeto/{tipoId}");
        var excluirGerenteEmUso = await admin.DeleteAsync($"/api/configuracoes/tipos-gerente/{tipoGerente}");

        Assert.Equal(HttpStatusCode.BadRequest, nomeRepetido.StatusCode);
        Assert.True((await nomeRepetido.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("Nome", out _));
        Assert.Equal(HttpStatusCode.BadRequest, semGerente.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, siglaRepetida.StatusCode);
        Assert.True((await siglaRepetida.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("Sigla", out _));
        Assert.Equal("PF", detalhe.GetProperty("sigla").GetString());
        Assert.Equal("PF00001", detalhe.GetProperty("proximoCodigo").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, excluirGerenteEmUso.StatusCode);
    }

    [Fact]
    public async Task ProjetoComVariosGerentes_ShouldSugerirProximoCodigoEBloquearExclusaoDoTipoEmUso()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerenteProjeto = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var gerenteTecnico = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var tipoProjeto = await CriarTipoDeGerenteAsync(admin, "Gerente de Projeto");
        var tipoTecnico = await CriarTipoDeGerenteAsync(admin, "Gerente Técnico");
        var tipoId = await IdAsync(await CriarTipoDeProjetoAsync(admin, "Projeto Fechado", "PF", true, (tipoProjeto, true), (tipoTecnico, false)));
        var contaId = await TestAuthHelper.CriarContaAsync(admin);

        var sugestao = await admin.GetFromJsonAsync<JsonElement>($"/api/configuracoes/tipos-projeto/{tipoId}/proximo-codigo");
        var criar = await admin.PostAsJsonAsync("/api/projetos", NovoProjeto(contaId, sugestao.GetProperty("codigo").GetString()!, tipoId,
            [new { tipoGerenteId = tipoProjeto, parceiroId = gerenteProjeto }, new { tipoGerenteId = tipoTecnico, parceiroId = gerenteTecnico }]));
        var projetoId = (await criar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var proximaSugestao = await admin.GetFromJsonAsync<JsonElement>($"/api/configuracoes/tipos-projeto/{tipoId}/proximo-codigo");
        var detalhe = await admin.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoId}");
        var excluirTipo = await admin.DeleteAsync($"/api/configuracoes/tipos-projeto/{tipoId}");
        var mudarSigla = await admin.PutAsJsonAsync($"/api/configuracoes/tipos-projeto/{tipoId}", new
        {
            nome = "Projeto Fechado",
            sigla = "ZZ",
            controlaCustoEVenda = true,
            gerentes = new[] { new { tipoGerenteId = tipoProjeto, obrigatorio = true } },
        });

        Assert.Equal("PF00001", sugestao.GetProperty("codigo").GetString());
        Assert.Equal(HttpStatusCode.Created, criar.StatusCode);
        Assert.Equal("PF00002", proximaSugestao.GetProperty("codigo").GetString());
        Assert.Equal(2, detalhe.GetProperty("gerentes").GetArrayLength());
        Assert.Equal(gerenteProjeto, detalhe.GetProperty("gerenteResponsavelId").GetGuid());
        Assert.Equal("PROP-1", detalhe.GetProperty("codigoProposta").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, excluirTipo.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, mudarSigla.StatusCode);
    }

    [Fact]
    public async Task Projeto_ComCodigoLivre_ShouldNaoConsumirASequenciaDoTipo()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerente = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var tipoGerente = await CriarTipoDeGerenteAsync(admin, "Gerente de Projeto");
        var tipoId = await IdAsync(await CriarTipoDeProjetoAsync(admin, "Projeto Fechado", "PF", true, (tipoGerente, true)));
        var contaId = await TestAuthHelper.CriarContaAsync(admin);
        object[] gerentes = [new { tipoGerenteId = tipoGerente, parceiroId = gerente }];

        var livre = await admin.PostAsJsonAsync("/api/projetos", NovoProjeto(contaId, "ALFA-2026", tipoId, gerentes));
        var repetido = await admin.PostAsJsonAsync("/api/projetos", NovoProjeto(contaId, "ALFA-2026", tipoId, gerentes));
        var invalido = await admin.PostAsJsonAsync("/api/projetos", NovoProjeto(contaId, "COM ESPACO", tipoId, gerentes));
        var sugestao = await admin.GetFromJsonAsync<JsonElement>($"/api/configuracoes/tipos-projeto/{tipoId}/proximo-codigo");

        Assert.Equal(HttpStatusCode.Created, livre.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, repetido.StatusCode);
        Assert.True((await repetido.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("CodigoProjeto", out _));
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        Assert.Equal("PF00001", sugestao.GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Projeto_DeTipoQueNaoControlaCustoEVenda_ShouldNaoExigirNemExibirValores()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerente = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var tipoGerente = await CriarTipoDeGerenteAsync(admin, "Gerente de Projeto");
        var tipoAms = await IdAsync(await CriarTipoDeProjetoAsync(admin, "AMS", "AMS", false, (tipoGerente, true)));
        var tipoFechado = await IdAsync(await CriarTipoDeProjetoAsync(admin, "Projeto Fechado", "PF", true, (tipoGerente, true)));
        var contaId = await TestAuthHelper.CriarContaAsync(admin);
        object[] gerentes = [new { tipoGerenteId = tipoGerente, parceiroId = gerente }];

        var ams = await admin.PostAsJsonAsync("/api/projetos", NovoProjeto(contaId, "AMS-1", tipoAms, gerentes, custo: null, venda: null));
        var fechadoSemValores = await admin.PostAsJsonAsync("/api/projetos", NovoProjeto(contaId, "PF-1", tipoFechado, gerentes, custo: null, venda: null));
        var corpoAms = await ams.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, ams.StatusCode);
        Assert.False(corpoAms.GetProperty("controlaCustoEVenda").GetBoolean());
        Assert.Equal(JsonValueKind.Null, corpoAms.GetProperty("valorVenda").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest, fechadoSemValores.StatusCode);
        Assert.True((await fechadoSemValores.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("CustoComercialPlanejado", out _));
    }

    [Fact]
    public async Task TipoDeProjeto_ReligandoCustoEVenda_ShouldRecalcularImpostosComPercentualVigente()
    {
        var (admin, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerente = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var tipoGerente = await CriarTipoDeGerenteAsync(admin, "Gerente de Projeto");
        var tipoId = await IdAsync(await CriarTipoDeProjetoAsync(admin, "Projeto Fechado", "PF", true, (tipoGerente, true)));
        var outroTipoId = await IdAsync(await CriarTipoDeProjetoAsync(admin, "AMS", "AMS", false, (tipoGerente, true)));
        var contaId = await TestAuthHelper.CriarContaAsync(admin);
        object[] gerentes = [new { tipoGerenteId = tipoGerente, parceiroId = gerente }];
        var projetoId = await IdAsync(await admin.PostAsJsonAsync("/api/projetos", NovoProjeto(contaId, "PF-1", tipoId, gerentes)));
        var outroProjetoId = await IdAsync(await admin.PostAsJsonAsync("/api/projetos", NovoProjeto(contaId, "AMS-1", outroTipoId, gerentes, custo: null, venda: null)));

        async Task DefinirControleAsync(bool controlaCustoEVenda)
            => (await admin.PutAsJsonAsync($"/api/configuracoes/tipos-projeto/{tipoId}", new
            {
                nome = "Projeto Fechado",
                sigla = "PF",
                controlaCustoEVenda,
                gerentes = new[] { new { tipoGerenteId = tipoGerente, obrigatorio = true } },
            })).EnsureSuccessStatusCode();

        await DefinirControleAsync(false);
        (await admin.PutAsJsonAsync($"/api/organizacoes/{organizacaoId}", new
        {
            nome = "Org",
            razaoSocial = "Org Ltda",
            endereco = "Rua",
            bairro = "Centro",
            cidade = "SP",
            cep = "01000000",
            uf = "SP",
            email = "o@o.com",
            telefone = "11987654321",
            percentualImposto = 30,
        })).EnsureSuccessStatusCode();
        var desligado = await admin.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoId}");
        await DefinirControleAsync(true);
        var religado = await admin.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoId}");
        var outroProjeto = await admin.GetFromJsonAsync<JsonElement>($"/api/projetos/{outroProjetoId}");

        Assert.Equal(JsonValueKind.Null, desligado.GetProperty("impostos").ValueKind);
        Assert.Equal(1000m, religado.GetProperty("custoComercialPlanejado").GetDecimal());
        Assert.Equal(2000m, religado.GetProperty("valorVenda").GetDecimal());
        Assert.Equal(600m, religado.GetProperty("impostos").GetDecimal());
        Assert.Equal(400m, religado.GetProperty("margemPlanejada").GetDecimal());
        Assert.Equal(JsonValueKind.Null, outroProjeto.GetProperty("impostos").ValueKind);
    }

    [Fact]
    public async Task Proposta_ShouldEnviarBaixarSubstituirERemover()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerente = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var projetoId = await TestAuthHelper.CriarProjetoAsync(admin, gerente);
        byte[] conteudo = Encoding.UTF8.GetBytes("conteudo da proposta");

        static MultipartFormDataContent Arquivo(byte[] bytes, string nome) => new() { { new ByteArrayContent(bytes), "arquivo", nome } };

        var enviar = await admin.PutAsync($"/api/projetos/{projetoId}/proposta", Arquivo(conteudo, "proposta.pdf"));
        var baixar = await admin.GetAsync($"/api/projetos/{projetoId}/proposta");
        var detalhe = await admin.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoId}");
        var formatoInvalido = await admin.PutAsync($"/api/projetos/{projetoId}/proposta", Arquivo(conteudo, "malware.exe"));
        var semArquivo = await admin.PutAsync($"/api/projetos/{projetoId}/proposta", new MultipartFormDataContent());
        var acimaDoLimite = await admin.PutAsync($"/api/projetos/{projetoId}/proposta", Arquivo(new byte[10 * 1024 * 1024 + 1], "grande.pdf"));
        var substituir = await admin.PutAsync($"/api/projetos/{projetoId}/proposta", Arquivo(Encoding.UTF8.GetBytes("novo"), "nova.docx"));
        var remover = await admin.DeleteAsync($"/api/projetos/{projetoId}/proposta");
        var baixarRemovida = await admin.GetAsync($"/api/projetos/{projetoId}/proposta");

        Assert.Equal(HttpStatusCode.OK, enviar.StatusCode);
        Assert.Equal(HttpStatusCode.OK, baixar.StatusCode);
        Assert.Equal("application/pdf", baixar.Content.Headers.ContentType?.MediaType);
        Assert.Equal(conteudo, await baixar.Content.ReadAsByteArrayAsync());
        Assert.Equal("proposta.pdf", detalhe.GetProperty("arquivoProposta").GetProperty("nome").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, formatoInvalido.StatusCode);
        Assert.True((await formatoInvalido.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("Arquivo", out _));
        Assert.Equal(HttpStatusCode.BadRequest, semArquivo.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, acimaDoLimite.StatusCode);
        Assert.Equal(HttpStatusCode.OK, substituir.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, remover.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, baixarRemovida.StatusCode);
    }

    [Fact]
    public async Task Proposta_DeOutraOrganizacao_ShouldFicarInacessivel()
    {
        var (adminA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (adminB, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerente = await TestAuthHelper.CriarGerenteAsync(factory, adminA);
        var projetoId = await TestAuthHelper.CriarProjetoAsync(adminA, gerente);
        var conteudo = new MultipartFormDataContent { { new ByteArrayContent([1, 2, 3]), "arquivo", "proposta.pdf" } };
        (await adminA.PutAsync($"/api/projetos/{projetoId}/proposta", conteudo)).EnsureSuccessStatusCode();

        var baixar = await adminB.GetAsync($"/api/projetos/{projetoId}/proposta");
        var tiposDeB = await adminB.GetFromJsonAsync<JsonElement>("/api/configuracoes/tipos-projeto");

        Assert.Equal(HttpStatusCode.NotFound, baixar.StatusCode);
        Assert.Equal(0, tiposDeB.GetArrayLength());
    }

    [Fact]
    public async Task Configuracoes_ComoColaborador_ShouldSerNegadas()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var colaborador = await TestAuthHelper.CriarMembroAsync(factory, admin);

        var listar = await colaborador.Cliente.GetAsync("/api/configuracoes/tipos-projeto");
        var criar = await colaborador.Cliente.PostAsJsonAsync("/api/configuracoes/tipos-gerente", new { nome = "Qualquer" });
        var vinculos = await colaborador.Cliente.GetAsync("/api/vinculos");

        Assert.Equal(HttpStatusCode.Forbidden, listar.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, criar.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, vinculos.StatusCode);
    }

    [Fact]
    public async Task Gestor_ShouldCriarProjetoSomenteComoAdministrador_EListarTipos()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gestor = await TestAuthHelper.CriarMembroAsync(factory, admin, funcao: "GerenteDeProjetos", perfil: "Gestor", nome: "Gestora");
        await TestAuthHelper.ObterTiposAsync(admin);

        var listar = await gestor.Cliente.GetAsync("/api/configuracoes/tipos-projeto");
        var criar = await gestor.Cliente.PostAsJsonAsync("/api/configuracoes/tipos-gerente", new { nome = "Qualquer" });

        Assert.Equal(HttpStatusCode.OK, listar.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, criar.StatusCode);
    }

    [Fact]
    public async Task Vinculos_ShouldMontarMatrizSalvarEmLoteEDesativar()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerente = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var projetoA = await TestAuthHelper.CriarProjetoAsync(admin, gerente);
        var projetoB = await TestAuthHelper.CriarProjetoAsync(admin, gerente);
        var maria = await TestAuthHelper.CriarMembroAsync(factory, admin, nome: "Maria");
        var joao = await TestAuthHelper.CriarMembroAsync(factory, admin, nome: "Joao");

        var salvar = await admin.PutAsJsonAsync("/api/vinculos", new { projetoId = projetoA, parceiroId = maria.ParceiroId, quantidadeHorasParceiro = 40, custoHoraParceiroEspecifico = (decimal?)null });
        var editar = await admin.PutAsJsonAsync("/api/vinculos", new { projetoId = projetoA, parceiroId = maria.ParceiroId, quantidadeHorasParceiro = 60, custoHoraParceiroEspecifico = 100m });
        var vinculoId = (await salvar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var lote = await admin.PostAsJsonAsync("/api/vinculos/lote", new
        {
            modo = "ColaboradoresEmUmProjeto",
            projetoIds = new[] { projetoA },
            parceiroIds = new[] { maria.ParceiroId, joao.ParceiroId },
            quantidadeHorasParceiro = 10,
        });
        var loteDeUmColaborador = await admin.PostAsJsonAsync("/api/vinculos/lote", new
        {
            modo = "ColaboradorEmVariosProjetos",
            projetoIds = new[] { projetoA, projetoB },
            parceiroIds = new[] { maria.ParceiroId },
            quantidadeHorasParceiro = 10,
        });
        var loteInvalido = await admin.PostAsJsonAsync("/api/vinculos/lote", new
        {
            modo = "ColaboradoresEmUmProjeto",
            projetoIds = new[] { projetoA, projetoB },
            parceiroIds = new[] { maria.ParceiroId },
            quantidadeHorasParceiro = 10,
        });
        var matriz = await admin.GetFromJsonAsync<JsonElement>("/api/vinculos");
        var inativar = await admin.PatchAsync($"/api/vinculos/{vinculoId}/inativar", null);
        var apenasAtivos = await admin.GetFromJsonAsync<JsonElement>("/api/vinculos?ativo=true");
        var apontar = await TestAuthHelper.ApontarAsync(maria.Cliente, projetoA);

        Assert.Equal(HttpStatusCode.OK, salvar.StatusCode);
        Assert.Equal(60, (await editar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("horasPlanejadas").GetInt32());
        var resultadoLote = await lote.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, resultadoLote.GetProperty("criados").GetInt32());
        Assert.Equal(1, resultadoLote.GetProperty("jaExistiam").GetInt32());
        var resultadoDeUm = await loteDeUmColaborador.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, resultadoDeUm.GetProperty("criados").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, loteInvalido.StatusCode);
        Assert.Equal(2, matriz.GetProperty("projetos").GetArrayLength());
        Assert.Equal(3, matriz.GetProperty("vinculos").GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, inativar.StatusCode);
        Assert.Equal(2, apenasAtivos.GetProperty("vinculos").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, apontar.StatusCode);
    }

    [Fact]
    public async Task Vinculos_ComoGestor_ShouldLimitarAosProjetosQueGerencia()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gestor = await TestAuthHelper.CriarMembroAsync(factory, admin, funcao: "GerenteDeProjetos", perfil: "Gestor", nome: "Gestora");
        var outroGerente = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var projetoDoGestor = await TestAuthHelper.CriarProjetoAsync(admin, gestor.ParceiroId);
        var projetoDeOutro = await TestAuthHelper.CriarProjetoAsync(admin, outroGerente);
        var consultor = await TestAuthHelper.CriarMembroAsync(factory, admin, nome: "Consultor");

        var vincular = await gestor.Cliente.PutAsJsonAsync("/api/vinculos", new { projetoId = projetoDoGestor, parceiroId = consultor.ParceiroId, quantidadeHorasParceiro = 20, custoHoraParceiroEspecifico = (decimal?)null });
        var vincularEmOutro = await gestor.Cliente.PutAsJsonAsync("/api/vinculos", new { projetoId = projetoDeOutro, parceiroId = consultor.ParceiroId, quantidadeHorasParceiro = 20, custoHoraParceiroEspecifico = (decimal?)null });
        var matriz = await gestor.Cliente.GetFromJsonAsync<JsonElement>("/api/vinculos");
        var corpoVinculo = await vincular.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, vincular.StatusCode);
        Assert.Equal(JsonValueKind.Null, corpoVinculo.GetProperty("custoPlanejado").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, vincularEmOutro.StatusCode);
        Assert.Equal(projetoDoGestor, Assert.Single(matriz.GetProperty("projetos").EnumerateArray()).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task GestorQueEGerenteSecundario_ShouldGerenciarEquipeDoProjeto()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var principal = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var secundario = await TestAuthHelper.CriarMembroAsync(factory, admin, funcao: "GerenteDeProjetos", perfil: "Gestor", nome: "Secundario");
        var tipoPrincipal = await CriarTipoDeGerenteAsync(admin, "Gerente de Projeto");
        var tipoTecnico = await CriarTipoDeGerenteAsync(admin, "Gerente Técnico");
        var tipoId = await IdAsync(await CriarTipoDeProjetoAsync(admin, "Projeto Fechado", "PF", true, (tipoPrincipal, true), (tipoTecnico, false)));
        var contaId = await TestAuthHelper.CriarContaAsync(admin);
        var criar = await admin.PostAsJsonAsync("/api/projetos", NovoProjeto(contaId, "PF00001", tipoId,
            [new { tipoGerenteId = tipoPrincipal, parceiroId = principal }, new { tipoGerenteId = tipoTecnico, parceiroId = secundario.ParceiroId }]));
        var projetoId = (await criar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var equipe = await secundario.Cliente.GetAsync($"/api/projetos/{projetoId}/equipe");
        var visiveis = await secundario.Cliente.GetFromJsonAsync<JsonElement>("/api/projetos");

        Assert.Equal(HttpStatusCode.OK, equipe.StatusCode);
        Assert.Equal(projetoId, Assert.Single(visiveis.EnumerateArray()).GetProperty("id").GetGuid());
    }
}
