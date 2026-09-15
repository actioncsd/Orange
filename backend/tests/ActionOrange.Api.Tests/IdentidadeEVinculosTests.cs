using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ActionOrange.Api.Tests;

public class IdentidadeEVinculosTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const int FuncaoDesenvolvedor = 4;
    private const int PerfilGestor = 2;

    private static async Task<JsonElement> LoginAsync(HttpClient client, string email, string senha = "SenhaForte123")
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<JsonElement>() : default;
    }

    [Fact]
    public async Task Login_AposCadastro_ShouldEntrarComoAdministradorDaOrganizacaoCriada()
    {
        var client = factory.CreateClient();
        var (organizacaoId, usuarioId, email, senha) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(client);

        var usuario = (await LoginAsync(client, email, senha)).GetProperty("usuario");

        Assert.Equal(usuarioId, usuario.GetProperty("id").GetGuid());
        Assert.Equal(organizacaoId, usuario.GetProperty("organizacaoId").GetGuid());
        Assert.Equal("Administrador", usuario.GetProperty("perfil").GetString());
    }

    [Fact]
    public async Task Usuarios_ShouldListarOProprioAdministradorComoAcessoDaOrganizacao()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var usuarios = await admin.GetFromJsonAsync<JsonElement>("/api/usuarios");

        Assert.Equal("Administrador", Assert.Single(usuarios.EnumerateArray()).GetProperty("perfil").GetString());
    }

    [Fact]
    public async Task CriarAcesso_ComPerfilGestor_ShouldEntrarComPerfilDoVinculo()
    {
        var (admin, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var parceiroId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoDesenvolvedor);
        var email = TestAuthHelper.ProximoEmail();

        (await admin.PostAsJsonAsync("/api/usuarios", new { parceiroId, nome = "Gestora", email, senha = "SenhaForte123", perfil = PerfilGestor }))
            .EnsureSuccessStatusCode();

        var usuario = (await LoginAsync(factory.CreateClient(), email)).GetProperty("usuario");

        Assert.Equal("Gestor", usuario.GetProperty("perfil").GetString());
        Assert.Equal(parceiroId, usuario.GetProperty("parceiroId").GetGuid());
        Assert.Equal(organizacaoId, usuario.GetProperty("organizacaoId").GetGuid());
    }

    [Fact]
    public async Task CriarAcesso_ParaParceiroQueJaTemAcesso_ShouldReturnBadRequest()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var parceiroId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoDesenvolvedor);
        await TestAuthHelper.CriarAcessoColaboradorAsync(admin, parceiroId);

        var response = await admin.PostAsJsonAsync("/api/usuarios", new
        {
            parceiroId,
            nome = "Outro acesso",
            email = TestAuthHelper.ProximoEmail(),
            senha = "SenhaForte123",
            perfil = 3,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InativarAcesso_ShouldImpedirLoginNaOrganizacao()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var parceiroId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoDesenvolvedor);
        var email = await TestAuthHelper.CriarAcessoColaboradorAsync(admin, parceiroId);
        var usuarioId = (await LoginAsync(factory.CreateClient(), email)).GetProperty("usuario").GetProperty("id").GetGuid();

        (await admin.PatchAsync($"/api/usuarios/{usuarioId}/inativar", null)).EnsureSuccessStatusCode();
        var login = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, senha = "SenhaForte123" });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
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
