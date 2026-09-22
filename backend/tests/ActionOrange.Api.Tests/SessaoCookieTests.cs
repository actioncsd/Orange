using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ActionOrange.Api.Tests;

public class SessaoCookieTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private static object NovaOrganizacaoRequest() => new
    {
        cnpj = TestAuthHelper.ProximoCnpj(),
        nome = "Segunda Organizacao",
        razaoSocial = "Segunda Organizacao Ltda",
        endereco = "Rua B, 200",
        bairro = "Centro",
        cidade = "Campinas",
        cep = "13000000",
        uf = "SP",
        email = "contato@segunda.com",
        telefone = "19987654321",
        percentualImposto = 8,
    };

    private async Task AlterarNoBancoAsync(Func<AppDbContext, Task> alteracao)
    {
        using var scope = factory.Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await alteracao(contexto);
        await contexto.SaveChangesAsync();
    }

    [Fact]
    public async Task Login_ShouldGravarCookieHttpOnlySecureLaxESemTokenNoCorpo()
    {
        var client = factory.CreateClient();
        var (organizacaoId, _, email, senha) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(factory.CreateClient());

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });
        var corpo = await response.Content.ReadFromJsonAsync<JsonElement>();

        var cookieSessao = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("orange.sid=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookieSessao, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookieSessao, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookieSessao, StringComparison.OrdinalIgnoreCase);
        Assert.True(response.Headers.Contains(TestAuthHelper.CabecalhoCsrf));

        Assert.False(corpo.TryGetProperty("token", out _));
        Assert.Equal(organizacaoId, corpo.GetProperty("usuario").GetProperty("organizacaoId").GetGuid());
        Assert.Equal(organizacaoId, Assert.Single(corpo.GetProperty("organizacoes").EnumerateArray()).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task RequisicaoSemSessao_ShouldReturnUnauthorizedSemRedirecionar()
    {
        var client = factory.CreateClient();

        var projetos = await client.GetAsync("/api/projetos");
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, projetos.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Null(projetos.Headers.Location);
    }

    [Fact]
    public async Task AlteracaoSemTokenCsrf_ShouldReturnBadRequestSemGravar()
    {
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        client.DefaultRequestHeaders.Remove(TestAuthHelper.CabecalhoCsrf);

        var response = await client.PostAsJsonAsync("/api/contas", TestAuthHelper.ContaRequest());
        var contas = await client.GetFromJsonAsync<JsonElement>("/api/contas");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(contas.EnumerateArray());
    }

    [Fact]
    public async Task TokenCsrfDeOutraSessao_ShouldReturnBadRequest()
    {
        var (clientA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (clientB, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        clientA.DefaultRequestHeaders.Remove(TestAuthHelper.CabecalhoCsrf);
        clientA.DefaultRequestHeaders.Add(TestAuthHelper.CabecalhoCsrf, clientB.DefaultRequestHeaders.GetValues(TestAuthHelper.CabecalhoCsrf));

        var response = await clientA.PostAsJsonAsync("/api/organizacoes", NovaOrganizacaoRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Csrf_ShouldEmitirTokenParaAIdentidadeAtual()
    {
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        client.DefaultRequestHeaders.Remove(TestAuthHelper.CabecalhoCsrf);

        var token = (await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf")).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Add(TestAuthHelper.CabecalhoCsrf, token);

        var response = await client.PostAsJsonAsync("/api/organizacoes", NovaOrganizacaoRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ShouldEncerrarSessao()
    {
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var logout = await client.PostAsync("/api/auth/logout", null);
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task InativarAcesso_ShouldDerrubarSessaoJaAberta()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var membro = await TestAuthHelper.CriarMembroAsync(factory, admin);

        var colaborador = factory.CreateClient();
        await TestAuthHelper.LoginAsync(colaborador, membro.Email);
        var antes = await colaborador.GetAsync("/api/auth/me");

        (await admin.PatchAsync($"/api/equipe/{membro.ParceiroId}/inativar", null)).EnsureSuccessStatusCode();
        var depois = await colaborador.GetAsync("/api/me/projetos");

        Assert.Equal(HttpStatusCode.OK, antes.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, depois.StatusCode);
    }

    [Fact]
    public async Task SecurityStampRenovado_ShouldDerrubarSessaoJaAberta()
    {
        var client = factory.CreateClient();
        var (_, usuarioId, email, senha) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(client);
        await TestAuthHelper.LoginAsync(client, email, senha);

        await AlterarNoBancoAsync(async contexto =>
            (await contexto.Usuarios.SingleAsync(u => u.Id == usuarioId)).RenovarSecurityStamp());

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task OrganizacaoSuspensa_ShouldDerrubarSessaoJaAberta()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        await AlterarNoBancoAsync(async contexto =>
            (await contexto.Organizacoes.SingleAsync(o => o.Id == organizacaoId)).Suspender());

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/projetos")).StatusCode);
    }

    [Fact]
    public async Task TrocarOrganizacao_ShouldReemitirSessaoComDadosDaNovaOrganizacao()
    {
        var client = factory.CreateClient();
        var (organizacaoA, _, email, senha) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(client);
        await TestAuthHelper.LoginAsync(client, email, senha);
        var contaNaA = await client.PostAsJsonAsync("/api/contas", new
        {
            cnpj = TestAuthHelper.ProximoCnpj(), nome = "Cliente da A", razaoSocial = "Cliente da A Ltda", endereco = "Av 1, 10",
            bairro = "Centro", cidade = "Sao Paulo", cep = "01000000", uf = "SP", email = "cliente@a.com", telefone = "11912345678",
        });
        contaNaA.EnsureSuccessStatusCode();

        var criada = await client.PostAsJsonAsync("/api/organizacoes", NovaOrganizacaoRequest());
        var organizacaoB = (await criada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var troca = await client.PostAsJsonAsync("/api/auth/trocar-organizacao", new { organizacaoId = organizacaoB });
        TestAuthHelper.GuardarTokenCsrf(client, troca);
        var sessao = await troca.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, troca.StatusCode);
        Assert.Equal(organizacaoB, sessao.GetProperty("usuario").GetProperty("organizacaoId").GetGuid());
        Assert.Equal(2, sessao.GetProperty("organizacoes").GetArrayLength());

        // Os dados passam a ser os da organização B, e o próximo login já entra nela.
        var atual = await client.GetFromJsonAsync<JsonElement>("/api/organizacoes/atual");
        var contas = await client.GetFromJsonAsync<JsonElement>("/api/contas");
        Assert.Equal(organizacaoB, atual.GetProperty("id").GetGuid());
        Assert.Empty(contas.EnumerateArray());

        var novoLogin = await TestAuthHelper.LoginAsync(factory.CreateClient(), email, senha);
        Assert.Equal(organizacaoB, novoLogin.GetProperty("usuario").GetProperty("organizacaoId").GetGuid());
        Assert.NotEqual(organizacaoA, organizacaoB);
    }

    [Fact]
    public async Task TrocarOrganizacao_ParaOrganizacaoSemVinculo_ShouldReturnForbidden()
    {
        var (client, organizacaoA) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (_, organizacaoDeOutraPessoa) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var troca = await client.PostAsJsonAsync("/api/auth/trocar-organizacao", new { organizacaoId = organizacaoDeOutraPessoa });
        var atual = await client.GetFromJsonAsync<JsonElement>("/api/organizacoes/atual");

        Assert.Equal(HttpStatusCode.Forbidden, troca.StatusCode);
        Assert.Equal(organizacaoA, atual.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task AdminDaPlataformaSemOrganizacao_ShouldNaoAcessarDadosDeTenant()
    {
        const string email = "plataforma@orange.local";
        var senhaHash = factory.Services.GetRequiredService<IPasswordHasher>().Hash("SenhaForte123");
        await AlterarNoBancoAsync(contexto =>
        {
            contexto.Usuarios.Add(Usuario.CriarAdminPlataforma("Admin Plataforma", email, senhaHash));
            return Task.CompletedTask;
        });

        var client = factory.CreateClient();
        var sessao = await TestAuthHelper.LoginAsync(client, email, "SenhaForte123");

        Assert.True(sessao.GetProperty("ehAdminPlataforma").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/plataforma/organizacoes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/projetos")).StatusCode);
    }
}

public class LimiteDeTentativasFactory : CustomWebApplicationFactory
{
    public const int Limite = 3;

    protected override int TentativasPorMinuto => Limite;
}

public class LimiteDeTentativasTests(LimiteDeTentativasFactory factory) : IClassFixture<LimiteDeTentativasFactory>
{
    [Fact]
    public async Task Login_AcimaDoLimitePorMinuto_ShouldReturnTooManyRequests()
    {
        var client = factory.CreateClient();
        var respostas = new List<HttpStatusCode>();

        for (var tentativa = 0; tentativa <= LimiteDeTentativasFactory.Limite; tentativa++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "ninguem@action.com", senha = "SenhaErrada123" });
            respostas.Add(response.StatusCode);
        }

        Assert.All(respostas.Take(LimiteDeTentativasFactory.Limite), status => Assert.Equal(HttpStatusCode.Unauthorized, status));
        Assert.Equal(HttpStatusCode.TooManyRequests, respostas[^1]);
    }
}

/// <summary>Front e API em sites diferentes: a sessão só sobrevive como cookie SameSite=None.</summary>
public class CookieEntreSitesFactory : CustomWebApplicationFactory
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        // UseSetting entra na configuração antes da inicialização ler a seção Autenticacao.
        builder.UseSetting("Autenticacao:CookieSameSite", "None");
    }
}

public class CookieEntreSitesTests(CookieEntreSitesFactory factory) : IClassFixture<CookieEntreSitesFactory>
{
    [Fact]
    public async Task ComSameSiteNone_ShouldEmitirCookiesSecureEParticionados()
    {
        var client = factory.CreateClient();
        var (_, _, email, senha) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(factory.CreateClient());

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });
        var cookies = response.Headers.GetValues("Set-Cookie").ToList();

        // Sem Secure o navegador recusa SameSite=None; sem Partitioned o Chrome descarta cookies de terceiros.
        foreach (var nome in new[] { "orange.sid", "orange.csrf" })
        {
            var cookie = Assert.Single(cookies, c => c.StartsWith($"{nome}=", StringComparison.Ordinal));
            Assert.Contains("samesite=none", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("partitioned", cookie, StringComparison.OrdinalIgnoreCase);
        }
    }
}
