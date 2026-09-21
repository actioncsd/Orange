using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ActionOrange.Api.Tests;

public class EquipeDaOrganizacaoTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private static Task<HttpResponseMessage> AtualizarMembroAsync(
        HttpClient client, Guid parceiroId, string perfil, string funcao = "Desenvolvedor", decimal custoHora = 80)
        => client.PutAsJsonAsync($"/api/equipe/{parceiroId}", new { perfil, funcao, tipoContrato = "CltPj8Horas", custoHora });

    private static async Task<Guid> ParceiroDaSessaoAsync(HttpClient client)
        => (await client.GetFromJsonAsync<JsonElement>("/api/auth/me")).GetProperty("usuario").GetProperty("parceiroId").GetGuid();

    [Fact]
    public async Task Login_AposCadastro_ShouldEntrarComoAdministradorDaOrganizacaoCriada()
    {
        var client = factory.CreateClient();
        var (organizacaoId, usuarioId, email, senha) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(client);

        var usuario = (await TestAuthHelper.LoginAsync(client, email, senha)).GetProperty("usuario");

        Assert.Equal(usuarioId, usuario.GetProperty("id").GetGuid());
        Assert.Equal(organizacaoId, usuario.GetProperty("organizacaoId").GetGuid());
        Assert.Equal("Administrador", usuario.GetProperty("perfil").GetString());
    }

    [Fact]
    public async Task Equipe_ShouldListarMembrosComDadosDaIdentidadeEParceirosLegadosSemAcesso()
    {
        var (admin, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var convidada = await TestAuthHelper.CriarMembroAsync(factory, admin, nome: "Consultora Convidada");
        var legadoId = await TestAuthHelper.CriarParceiroLegadoAsync(factory, organizacaoId, TestAuthHelper.ProximoCpf());

        var membros = (await admin.GetFromJsonAsync<JsonElement>("/api/equipe")).EnumerateArray().ToList();

        Assert.Equal(3, membros.Count);
        var membro = Assert.Single(membros, m => m.GetProperty("id").GetGuid() == convidada.ParceiroId);
        Assert.Equal(convidada.Email, membro.GetProperty("email").GetString());
        Assert.True(membro.GetProperty("possuiAcesso").GetBoolean());

        var legado = Assert.Single(membros, m => m.GetProperty("id").GetGuid() == legadoId);
        Assert.False(legado.GetProperty("possuiAcesso").GetBoolean());
        Assert.Equal(JsonValueKind.Null, legado.GetProperty("email").ValueKind);

        var busca = await admin.GetFromJsonAsync<JsonElement>("/api/equipe?busca=convidada");
        Assert.Equal(convidada.ParceiroId, Assert.Single(busca.EnumerateArray()).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task AlterarPerfil_ShouldDerrubarSessaoNaOrganizacaoEValerNoProximoLogin()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var membro = await TestAuthHelper.CriarMembroAsync(factory, admin);
        Assert.Equal(HttpStatusCode.OK, (await membro.Cliente.GetAsync("/api/auth/me")).StatusCode);

        var response = await AtualizarMembroAsync(admin, membro.ParceiroId, "Gestor", funcao: "GerenteDeProjetos", custoHora: 120);
        var atualizado = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Gestor", atualizado.GetProperty("perfil").GetString());
        Assert.Equal(120m, atualizado.GetProperty("custoHora").GetDecimal());
        Assert.Equal(HttpStatusCode.Unauthorized, (await membro.Cliente.GetAsync("/api/auth/me")).StatusCode);

        var novoLogin = await TestAuthHelper.LoginAsync(factory.CreateClient(), membro.Email);
        Assert.Equal("Gestor", novoLogin.GetProperty("usuario").GetProperty("perfil").GetString());
    }

    [Fact]
    public async Task InativarMembro_ShouldImpedirLoginNaOrganizacaoEReativarDevolveOAcesso()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var membro = await TestAuthHelper.CriarMembroAsync(factory, admin);

        (await admin.PatchAsync($"/api/equipe/{membro.ParceiroId}/inativar", null)).EnsureSuccessStatusCode();
        var loginInativo = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = membro.Email, senha = TestAuthHelper.Senha });

        (await admin.PatchAsync($"/api/equipe/{membro.ParceiroId}/ativar", null)).EnsureSuccessStatusCode();
        var loginReativado = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = membro.Email, senha = TestAuthHelper.Senha });

        Assert.Equal(HttpStatusCode.Unauthorized, loginInativo.StatusCode);
        Assert.Equal(HttpStatusCode.OK, loginReativado.StatusCode);
    }

    [Fact]
    public async Task UltimoAdministrador_ShouldNaoSerRebaixadoNemInativado()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var administradorId = await ParceiroDaSessaoAsync(admin);
        var outro = await TestAuthHelper.CriarMembroAsync(factory, admin);

        var rebaixarUnico = await AtualizarMembroAsync(admin, administradorId, "Colaborador", funcao: "Administrativo");
        var inativarASiMesmo = await admin.PatchAsync($"/api/equipe/{administradorId}/inativar", null);

        Assert.Equal(HttpStatusCode.BadRequest, rebaixarUnico.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, inativarASiMesmo.StatusCode);

        // Com outro Administrador ativo, rebaixar a si mesmo é permitido e a sessão já segue com o novo perfil.
        (await AtualizarMembroAsync(admin, outro.ParceiroId, "Administrador")).EnsureSuccessStatusCode();
        var rebaixarComOutroAdmin = await AtualizarMembroAsync(admin, administradorId, "Colaborador", funcao: "Administrativo");
        TestAuthHelper.GuardarTokenCsrf(admin, rebaixarComOutroAdmin);
        var sessao = await admin.GetFromJsonAsync<JsonElement>("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, rebaixarComOutroAdmin.StatusCode);
        Assert.Equal("Colaborador", sessao.GetProperty("usuario").GetProperty("perfil").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/equipe")).StatusCode);

        // O novo Administrador, agora único, também não pode ser inativado.
        var novoAdmin = factory.CreateClient();
        await TestAuthHelper.LoginAsync(novoAdmin, outro.Email);
        var rebaixarNovoUnico = await AtualizarMembroAsync(novoAdmin, outro.ParceiroId, "Gestor");
        Assert.Equal(HttpStatusCode.BadRequest, rebaixarNovoUnico.StatusCode);
    }

    [Fact]
    public async Task MudarFuncaoDeGerenteComProjetoAtivo_ShouldReturnBadRequest()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerenteId = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var projetoId = await TestAuthHelper.CriarProjetoAsync(admin, gerenteId);

        var comProjetoAtivo = await AtualizarMembroAsync(admin, gerenteId, "Gestor", funcao: "Qa");
        (await admin.PatchAsync($"/api/projetos/{projetoId}/inativar", null)).EnsureSuccessStatusCode();
        var semProjetoAtivo = await AtualizarMembroAsync(admin, gerenteId, "Gestor", funcao: "Qa");

        Assert.Equal(HttpStatusCode.BadRequest, comProjetoAtivo.StatusCode);
        Assert.Equal(HttpStatusCode.OK, semProjetoAtivo.StatusCode);
    }

    [Fact]
    public async Task CadastroManualDeParceiroEUsuarios_ShouldTerSidoRemovidos()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var criarParceiro = await admin.PostAsJsonAsync("/api/equipe", new
        {
            nome = "Sem convite", cpf = TestAuthHelper.ProximoCpf(), tipoContrato = 1, funcao = 4, custoHora = 50,
        });
        var usuarios = await admin.GetAsync("/api/usuarios");
        var parceiros = await admin.GetAsync("/api/parceiros");

        Assert.False(criarParceiro.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, usuarios.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, parceiros.StatusCode);
    }

    [Fact]
    public async Task ConviteParaParceiroLegadoQueJaTemAcesso_ShouldReturnBadRequest()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var membro = await TestAuthHelper.CriarMembroAsync(factory, admin);

        var response = await TestAuthHelper.ConvidarAsync(admin, TestAuthHelper.ProximoEmail(), parceiroExistenteId: membro.ParceiroId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_QuandoOrganizacaoSuspensa_ShouldReturnUnauthorized()
    {
        var client = factory.CreateClient();
        var (organizacaoId, _, email, senha) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(client);

        using (var scope = factory.Services.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var organizacao = await contexto.Organizacoes.SingleAsync(o => o.Id == organizacaoId);
            organizacao.Suspender();
            await contexto.SaveChangesAsync();
        }

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }
}
