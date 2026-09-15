using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ActionOrange.Api.Tests;

public class PlataformaTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string Rota = "/api/plataforma/organizacoes";

    private async Task<(HttpClient Cliente, string Email)> AdminDaPlataformaAsync()
    {
        var email = TestAuthHelper.ProximoEmail();

        using (var scope = factory.Services.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(TestAuthHelper.Senha);
            contexto.Usuarios.Add(Usuario.CriarAdminPlataforma("Admin da Plataforma", email, hash));
            await contexto.SaveChangesAsync();
        }

        var cliente = factory.CreateClient();
        await TestAuthHelper.LoginAsync(cliente, email);
        return (cliente, email);
    }

    private static async Task<JsonElement> BuscarPorCnpjAsync(HttpClient plataforma, string cnpj, bool? ativo = null)
    {
        var filtroAtivo = ativo is null ? string.Empty : $"&ativo={ativo.Value.ToString().ToLowerInvariant()}";
        return await plataforma.GetFromJsonAsync<JsonElement>($"{Rota}?busca={cnpj}{filtroAtivo}");
    }

    private async Task<(HttpClient Admin, string Email, Guid OrganizacaoId, string Cnpj)> OrganizacaoAsync()
    {
        var cnpj = TestAuthHelper.ProximoCnpj();
        var email = TestAuthHelper.ProximoEmail();
        var admin = factory.CreateClient();

        var cadastro = await admin.PostAsJsonAsync("/api/auth/cadastro", TestAuthHelper.CadastroRequest(cnpj: cnpj, emailAdministrador: email));
        cadastro.EnsureSuccessStatusCode();
        TestAuthHelper.GuardarTokenCsrf(admin, cadastro);
        var organizacaoId = (await cadastro.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("organizacao").GetProperty("id").GetGuid();

        return (admin, email, organizacaoId, cnpj);
    }

    [Fact]
    public async Task Backoffice_SemSerAdminDaPlataforma_ShouldNegarAcesso()
    {
        var (adminDaOrganizacao, _, organizacaoId, _) = await OrganizacaoAsync();

        var anonimo = await factory.CreateClient().GetAsync(Rota);
        var listar = await adminDaOrganizacao.GetAsync(Rota);
        var suspender = await adminDaOrganizacao.PatchAsync($"{Rota}/{organizacaoId}/suspender", null);

        Assert.Equal(HttpStatusCode.Unauthorized, anonimo.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, listar.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, suspender.StatusCode);
    }

    [Fact]
    public async Task Listar_ShouldTrazerContagensDeUsoEFiltrarPorCnpjENome()
    {
        var (admin, _, organizacaoId, cnpj) = await OrganizacaoAsync();
        var gerenteId = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var projetoId = await TestAuthHelper.CriarProjetoAsync(admin, gerenteId);
        var consultor = await TestAuthHelper.CriarMembroAsync(factory, admin);
        (await TestAuthHelper.AlocarAsync(admin, projetoId, consultor.ParceiroId)).EnsureSuccessStatusCode();
        (await TestAuthHelper.ApontarAsync(consultor.Cliente, projetoId)).EnsureSuccessStatusCode();
        var (plataforma, _) = await AdminDaPlataformaAsync();

        var organizacao = Assert.Single((await BuscarPorCnpjAsync(plataforma, cnpj)).EnumerateArray());
        var porNome = await plataforma.GetFromJsonAsync<JsonElement>($"{Rota}?busca=action consultoria");
        var suspensas = await BuscarPorCnpjAsync(plataforma, cnpj, ativo: false);

        Assert.Equal(organizacaoId, organizacao.GetProperty("id").GetGuid());
        Assert.True(organizacao.GetProperty("ativo").GetBoolean());
        Assert.Equal(3, organizacao.GetProperty("membrosAtivos").GetInt32());
        Assert.Equal(1, organizacao.GetProperty("administradoresAtivos").GetInt32());
        Assert.Equal(1, organizacao.GetProperty("projetosAtivos").GetInt32());
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), DateOnly.Parse(organizacao.GetProperty("ultimoApontamento").GetString()!));
        Assert.Contains(porNome.EnumerateArray(), o => o.GetProperty("id").GetGuid() == organizacaoId);
        Assert.Empty(suspensas.EnumerateArray());
    }

    [Fact]
    public async Task SuspenderOrganizacao_ShouldCortarOAcessoSoNelaEReativarDevolve()
    {
        var (adminA, emailAdminA, organizacaoA, _) = await OrganizacaoAsync();
        var (adminB, _, _, _) = await OrganizacaoAsync();
        var consultor = await TestAuthHelper.CriarMembroAsync(factory, adminA);
        // O consultor também é membro da organização B.
        (await TestAuthHelper.ConvidarAsync(adminB, consultor.Email)).EnsureSuccessStatusCode();
        (await factory.CreateClient().PostAsJsonAsync(
            $"/api/convites/{factory.Emails.UltimoTokenPara(consultor.Email)}/aceitar-conta-existente", new { senha = TestAuthHelper.Senha }))
            .EnsureSuccessStatusCode();
        var emailConvidado = TestAuthHelper.ProximoEmail();
        (await TestAuthHelper.ConvidarAsync(adminA, emailConvidado)).EnsureSuccessStatusCode();
        var (plataforma, _) = await AdminDaPlataformaAsync();

        var suspensao = await plataforma.PatchAsync($"{Rota}/{organizacaoA}/suspender", null);
        var suspensaDeNovo = await plataforma.PatchAsync($"{Rota}/{organizacaoA}/suspender", null);

        Assert.Equal(HttpStatusCode.OK, suspensao.StatusCode);
        Assert.False((await suspensao.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ativo").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, suspensaDeNovo.StatusCode);

        // Sessões abertas na organização caem; o login só oferece as organizações que continuam ativas.
        Assert.Equal(HttpStatusCode.Unauthorized, (await adminA.GetAsync("/api/auth/me")).StatusCode);
        var loginAdminA = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = emailAdminA, senha = TestAuthHelper.Senha });
        Assert.Equal(HttpStatusCode.Unauthorized, loginAdminA.StatusCode);
        var loginConsultor = await TestAuthHelper.LoginAsync(factory.CreateClient(), consultor.Email);
        Assert.NotEqual(organizacaoA, loginConsultor.GetProperty("usuario").GetProperty("organizacaoId").GetGuid());
        Assert.Single(loginConsultor.GetProperty("organizacoes").EnumerateArray());

        // Convite pendente da organização suspensa não pode ser aceito.
        var aceite = await factory.CreateClient().PostAsJsonAsync($"/api/convites/{factory.Emails.UltimoTokenPara(emailConvidado)}/aceitar-nova-conta", new
        {
            nome = "Tarde Demais", cpf = TestAuthHelper.ProximoCpf(), senha = TestAuthHelper.Senha, confirmarSenha = TestAuthHelper.Senha,
        });
        Assert.Equal(HttpStatusCode.BadRequest, aceite.StatusCode);

        var detalhe = await plataforma.GetFromJsonAsync<JsonElement>($"{Rota}/{organizacaoA}");
        Assert.Equal(emailAdminA, Assert.Single(detalhe.GetProperty("administradores").EnumerateArray()).GetProperty("email").GetString());

        (await plataforma.PatchAsync($"{Rota}/{organizacaoA}/reativar", null)).EnsureSuccessStatusCode();
        var loginReativado = await TestAuthHelper.LoginAsync(factory.CreateClient(), emailAdminA);
        Assert.Equal(organizacaoA, loginReativado.GetProperty("usuario").GetProperty("organizacaoId").GetGuid());
    }

    [Fact]
    public async Task OrganizacaoInexistente_ShouldReturnNotFound()
    {
        var (plataforma, _) = await AdminDaPlataformaAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await plataforma.GetAsync($"{Rota}/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await plataforma.PatchAsync($"{Rota}/{Guid.NewGuid()}/suspender", null)).StatusCode);
    }

    [Fact]
    public async Task RevogarAcessoDeAdminDaPlataforma_ShouldDerrubarASessaoDoBackoffice()
    {
        var (plataforma, email) = await AdminDaPlataformaAsync();
        Assert.Equal(HttpStatusCode.OK, (await plataforma.GetAsync(Rota)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var valorEmail = Domain.ValueObjects.Email.Create(email);
            var usuario = await contexto.Usuarios.SingleAsync(u => u.Email == valorEmail);
            contexto.Entry(usuario).Property(u => u.EhAdminPlataforma).CurrentValue = false;
            await contexto.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await plataforma.GetAsync(Rota)).StatusCode);
    }

    [Fact]
    public async Task AdminDaPlataformaQueEhColaboradorEmUmaOrganizacao_ShouldTerSoOPerfilDoVinculoNela()
    {
        var (adminDaOrganizacao, _, _, _) = await OrganizacaoAsync();
        var (_, emailPlataforma) = await AdminDaPlataformaAsync();
        (await TestAuthHelper.ConvidarAsync(adminDaOrganizacao, emailPlataforma)).EnsureSuccessStatusCode();

        var cliente = factory.CreateClient();
        var aceite = await cliente.PostAsJsonAsync(
            $"/api/convites/{factory.Emails.UltimoTokenPara(emailPlataforma)}/aceitar-conta-existente", new { senha = TestAuthHelper.Senha });
        aceite.EnsureSuccessStatusCode();
        TestAuthHelper.GuardarTokenCsrf(cliente, aceite);
        var sessao = await aceite.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(sessao.GetProperty("ehAdminPlataforma").GetBoolean());
        Assert.Equal("Colaborador", sessao.GetProperty("usuario").GetProperty("perfil").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync("/api/contas", TestAuthHelper.ContaRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/equipe")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync(Rota)).StatusCode);
    }
}
