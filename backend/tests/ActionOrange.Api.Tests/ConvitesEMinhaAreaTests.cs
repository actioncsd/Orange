using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class ConvitesEMinhaAreaTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const int FuncaoGerente = 6;
    private const string Senha = "SenhaForte123";

    private static Task<HttpResponseMessage> ConvidarAsync(
        HttpClient client, string email, Guid? projetoId, string perfil = "Colaborador", Guid? parceiroExistenteId = null)
        => client.PostAsJsonAsync("/api/convites", new
        {
            email,
            perfil,
            funcao = "Qa",
            tipoContrato = "CltPj8Horas",
            custoHora = 70,
            projetoId,
            horasPlanejadas = projetoId is null ? (int?)null : 40,
            custoHoraEspecifico = (decimal?)null,
            parceiroExistenteId,
        });

    private async Task<(HttpClient Client, JsonElement Sessao)> AceitarComNovaContaAsync(string email, string? cpf = null)
    {
        var client = factory.CreateClient();
        var token = factory.Emails.UltimoTokenPara(email);

        var response = await client.PostAsJsonAsync($"/api/convites/{token}/aceitar-nova-conta", new
        {
            nome = "Consultora Convidada",
            cpf = cpf ?? TestAuthHelper.ProximoCpf(),
            senha = Senha,
            confirmarSenha = Senha,
        });
        response.EnsureSuccessStatusCode();
        TestAuthHelper.GuardarTokenCsrf(client, response);

        return (client, await response.Content.ReadFromJsonAsync<JsonElement>());
    }

    private async Task<(HttpClient Admin, Guid ProjetoId)> OrganizacaoComProjetoAsync()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerente = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoGerente);
        return (admin, await TestAuthHelper.CriarProjetoAsync(admin, gerente));
    }

    private static Task<HttpResponseMessage> ApontarAsync(HttpClient client, Guid projetoId, decimal horas = 4)
        => client.PostAsJsonAsync("/api/me/apontamentos", new
        {
            projetoId,
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            descricaoAtividade = "Testes de regressão",
            horasAlocadas = horas,
        });

    [Fact]
    public async Task ConviteParaEmailNovo_AceitoComNovaConta_ShouldEntrarAlocadoComCondicoesDeQuemConvidou()
    {
        var (admin, projetoId) = await OrganizacaoComProjetoAsync();
        var email = TestAuthHelper.ProximoEmail();

        var envio = await ConvidarAsync(admin, email, projetoId);
        var token = factory.Emails.UltimoTokenPara(email);
        var paraAceite = await factory.CreateClient().GetFromJsonAsync<JsonElement>($"/api/convites/{token}");
        var (convidada, sessao) = await AceitarComNovaContaAsync(email);

        Assert.Equal(HttpStatusCode.Created, envio.StatusCode);
        Assert.False(paraAceite.GetProperty("contaExistente").GetBoolean());
        Assert.Equal("Colaborador", sessao.GetProperty("usuario").GetProperty("perfil").GetString());

        var projetos = await convidada.GetFromJsonAsync<JsonElement>("/api/me/projetos");
        var projeto = Assert.Single(projetos.EnumerateArray());
        Assert.Equal(projetoId, projeto.GetProperty("projetoId").GetGuid());
        Assert.Equal(40, projeto.GetProperty("horasPlanejadas").GetInt32());

        var parceiroId = sessao.GetProperty("usuario").GetProperty("parceiroId").GetGuid();
        var parceiros = await admin.GetFromJsonAsync<JsonElement>("/api/parceiros");
        var membro = Assert.Single(parceiros.EnumerateArray(), p => p.GetProperty("id").GetGuid() == parceiroId);
        Assert.Equal("Qa", membro.GetProperty("funcao").GetString());
        Assert.Equal(70m, membro.GetProperty("custoHora").GetDecimal());

        // O token é de uso único.
        var reuso = await factory.CreateClient().GetAsync($"/api/convites/{token}");
        Assert.Equal(HttpStatusCode.BadRequest, reuso.StatusCode);
    }

    [Fact]
    public async Task MesmaPessoaEmDuasOrganizacoes_ShouldVerEApontarNasDuasSemVazarDadosEntreElas()
    {
        var (adminA, projetoA) = await OrganizacaoComProjetoAsync();
        var (adminB, projetoB) = await OrganizacaoComProjetoAsync();
        var email = TestAuthHelper.ProximoEmail();

        (await ConvidarAsync(adminA, email, projetoA)).EnsureSuccessStatusCode();
        var (consultora, _) = await AceitarComNovaContaAsync(email);

        (await ConvidarAsync(adminB, email, projetoB)).EnsureSuccessStatusCode();
        var tokenB = factory.Emails.UltimoTokenPara(email);
        var paraAceiteB = await factory.CreateClient().GetFromJsonAsync<JsonElement>($"/api/convites/{tokenB}");
        var aceiteB = await consultora.PostAsJsonAsync($"/api/convites/{tokenB}/aceitar-conta-existente", new { senha = Senha });
        TestAuthHelper.GuardarTokenCsrf(consultora, aceiteB);
        var sessaoB = await aceiteB.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(paraAceiteB.GetProperty("contaExistente").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, aceiteB.StatusCode);
        Assert.Equal(2, sessaoB.GetProperty("organizacoes").GetArrayLength());

        // Minha área junta as duas organizações sem precisar trocar a organização ativa.
        Assert.Equal(2, (await consultora.GetFromJsonAsync<JsonElement>("/api/me/projetos")).GetArrayLength());
        Assert.Equal(HttpStatusCode.Created, (await ApontarAsync(consultora, projetoA, 3)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await ApontarAsync(consultora, projetoB, 5)).StatusCode);

        var meusApontamentos = await consultora.GetFromJsonAsync<JsonElement>("/api/me/apontamentos");
        var resumo = await consultora.GetFromJsonAsync<JsonElement>($"/api/me/resumo-dia?data={DateOnly.FromDateTime(DateTime.UtcNow):yyyy-MM-dd}");
        Assert.Equal(2, meusApontamentos.GetArrayLength());
        Assert.Equal(2, resumo.GetArrayLength());

        // Cada organização continua vendo só o que é dela.
        var apontamentosVistosPorA = await adminA.GetFromJsonAsync<JsonElement>("/api/apontamentos");
        var apontamentosVistosPorB = await adminB.GetFromJsonAsync<JsonElement>("/api/apontamentos");
        Assert.Equal(3m, Assert.Single(apontamentosVistosPorA.EnumerateArray()).GetProperty("horasAlocadas").GetDecimal());
        Assert.Equal(5m, Assert.Single(apontamentosVistosPorB.EnumerateArray()).GetProperty("horasAlocadas").GetDecimal());
    }

    [Fact]
    public async Task ConviteParaQuemJaEMembro_ShouldAlocarDiretoSemNovoEmail()
    {
        var (admin, projetoId) = await OrganizacaoComProjetoAsync();
        var email = TestAuthHelper.ProximoEmail();
        (await ConvidarAsync(admin, email, projetoId: null)).EnsureSuccessStatusCode();
        var (membro, _) = await AceitarComNovaContaAsync(email);
        var emailsAntes = factory.Emails.Enviados.Count(m => m.Destinatario == email);

        var alocacao = await ConvidarAsync(admin, email, projetoId);
        var resultado = await alocacao.Content.ReadFromJsonAsync<JsonElement>();
        var duplicada = await ConvidarAsync(admin, email, projetoId);

        Assert.Equal(HttpStatusCode.OK, alocacao.StatusCode);
        Assert.True(resultado.GetProperty("alocadoDiretamente").GetBoolean());
        Assert.Equal(emailsAntes, factory.Emails.Enviados.Count(m => m.Destinatario == email));
        Assert.Equal(HttpStatusCode.BadRequest, duplicada.StatusCode);
        Assert.Single((await membro.GetFromJsonAsync<JsonElement>("/api/me/projetos")).EnumerateArray());
    }

    [Fact]
    public async Task Gestor_ShouldConvidarSomenteColaboradorParaProjetoQueGerencia()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerenteId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoGerente);
        var outroGerenteId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoGerente);
        var projetoDoGestor = await TestAuthHelper.CriarProjetoAsync(admin, gerenteId);
        var projetoDeOutro = await TestAuthHelper.CriarProjetoAsync(admin, outroGerenteId);

        var emailGestor = TestAuthHelper.ProximoEmail();
        (await admin.PostAsJsonAsync("/api/usuarios", new { parceiroId = gerenteId, nome = "Gestor", email = emailGestor, senha = Senha, perfil = 2 }))
            .EnsureSuccessStatusCode();
        var gestor = factory.CreateClient();
        await TestAuthHelper.LoginAsync(gestor, emailGestor, Senha);

        var outroProjeto = await ConvidarAsync(gestor, TestAuthHelper.ProximoEmail(), projetoDeOutro);
        var perfilDeGestao = await ConvidarAsync(gestor, TestAuthHelper.ProximoEmail(), projetoDoGestor, perfil: "Administrador");
        var semProjeto = await ConvidarAsync(gestor, TestAuthHelper.ProximoEmail(), projetoId: null);
        var permitido = await ConvidarAsync(gestor, TestAuthHelper.ProximoEmail(), projetoDoGestor);

        Assert.Equal(HttpStatusCode.Forbidden, outroProjeto.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, perfilDeGestao.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, semProjeto.StatusCode);
        Assert.Equal(HttpStatusCode.Created, permitido.StatusCode);
    }

    [Fact]
    public async Task Colaborador_ShouldNaoConvidar()
    {
        var (admin, projetoId) = await OrganizacaoComProjetoAsync();
        var email = TestAuthHelper.ProximoEmail();
        (await ConvidarAsync(admin, email, projetoId)).EnsureSuccessStatusCode();
        var (colaborador, _) = await AceitarComNovaContaAsync(email);

        var response = await ConvidarAsync(colaborador, TestAuthHelper.ProximoEmail(), projetoId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ConviteCancelado_ShouldNaoPoderSerAceito()
    {
        var (admin, projetoId) = await OrganizacaoComProjetoAsync();
        var email = TestAuthHelper.ProximoEmail();
        var envio = await ConvidarAsync(admin, email, projetoId);
        var conviteId = (await envio.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("convite").GetProperty("id").GetGuid();
        var token = factory.Emails.UltimoTokenPara(email);

        (await admin.PatchAsync($"/api/convites/{conviteId}/cancelar", null)).EnsureSuccessStatusCode();
        var aceite = await factory.CreateClient().PostAsJsonAsync($"/api/convites/{token}/aceitar-nova-conta", new
        {
            nome = "Tarde Demais", cpf = TestAuthHelper.ProximoCpf(), senha = Senha, confirmarSenha = Senha,
        });
        var tokenInventado = await factory.CreateClient().GetAsync($"/api/convites/{new string('a', 64)}");

        Assert.Equal(HttpStatusCode.BadRequest, aceite.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tokenInventado.StatusCode);
    }

    [Fact]
    public async Task AceitarComContaExistente_ComSenhaErrada_ShouldNaoCriarVinculo()
    {
        var (adminA, projetoA) = await OrganizacaoComProjetoAsync();
        var (adminB, projetoB) = await OrganizacaoComProjetoAsync();
        var email = TestAuthHelper.ProximoEmail();
        (await ConvidarAsync(adminA, email, projetoA)).EnsureSuccessStatusCode();
        await AceitarComNovaContaAsync(email);
        (await ConvidarAsync(adminB, email, projetoB)).EnsureSuccessStatusCode();
        var tokenB = factory.Emails.UltimoTokenPara(email);

        var comSenhaErrada = await factory.CreateClient().PostAsJsonAsync($"/api/convites/{tokenB}/aceitar-conta-existente", new { senha = "SenhaErrada999" });
        var comNovaConta = await factory.CreateClient().PostAsJsonAsync($"/api/convites/{tokenB}/aceitar-nova-conta", new
        {
            nome = "Impostor", cpf = TestAuthHelper.ProximoCpf(), senha = Senha, confirmarSenha = Senha,
        });
        var convitesB = await adminB.GetFromJsonAsync<JsonElement>("/api/convites?apenasPendentes=true");

        Assert.Equal(HttpStatusCode.BadRequest, comSenhaErrada.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, comNovaConta.StatusCode);
        Assert.Equal("Pendente", Assert.Single(convitesB.EnumerateArray()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task ApontarEmProjetoDeOrganizacaoSemVinculo_ShouldReturnBadRequest()
    {
        var (adminA, projetoA) = await OrganizacaoComProjetoAsync();
        var (_, projetoDeOutraOrganizacao) = await OrganizacaoComProjetoAsync();
        var email = TestAuthHelper.ProximoEmail();
        (await ConvidarAsync(adminA, email, projetoA)).EnsureSuccessStatusCode();
        var (consultora, _) = await AceitarComNovaContaAsync(email);

        var response = await ApontarAsync(consultora, projetoDeOutraOrganizacao);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await consultora.GetFromJsonAsync<JsonElement>("/api/me/apontamentos")).EnumerateArray());
    }

    [Fact]
    public async Task ConviteComParceiroLegado_ShouldDarAcessoAoParceiroExistenteSemDuplicar()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var cpf = TestAuthHelper.ProximoCpf();
        var legado = await admin.PostAsJsonAsync("/api/parceiros", new { nome = "Parceiro Legado", cpf, tipoContrato = 1, funcao = 4, custoHora = 50 });
        var legadoId = (await legado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var totalAntes = (await admin.GetFromJsonAsync<JsonElement>("/api/parceiros")).GetArrayLength();
        var email = TestAuthHelper.ProximoEmail();

        (await ConvidarAsync(admin, email, projetoId: null, parceiroExistenteId: legadoId)).EnsureSuccessStatusCode();
        var (_, sessao) = await AceitarComNovaContaAsync(email, cpf);

        Assert.Equal(legadoId, sessao.GetProperty("usuario").GetProperty("parceiroId").GetGuid());
        Assert.Equal(totalAntes, (await admin.GetFromJsonAsync<JsonElement>("/api/parceiros")).GetArrayLength());
    }

    [Fact]
    public async Task MinhaArea_SemSessao_ShouldReturnUnauthorized()
    {
        var response = await factory.CreateClient().GetAsync("/api/me/projetos");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
