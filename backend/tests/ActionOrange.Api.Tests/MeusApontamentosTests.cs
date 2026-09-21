using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

/// <summary>Apontamento pela Minha área: vale a alocação ativa na equipe do projeto, gerida pelo Administrador ou Gestor.</summary>
public class MeusApontamentosTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private async Task<(HttpClient Admin, Guid ProjetoId, MembroDeTeste Consultor)> ProjetoComConsultorAsync()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerenteId = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var projetoId = await TestAuthHelper.CriarProjetoAsync(admin, gerenteId);
        var consultor = await TestAuthHelper.CriarMembroAsync(factory, admin);

        return (admin, projetoId, consultor);
    }

    [Fact]
    public async Task Apontar_ComAlocacaoAtiva_ShouldReturnCreated()
    {
        var (admin, projetoId, consultor) = await ProjetoComConsultorAsync();
        (await TestAuthHelper.AlocarAsync(admin, projetoId, consultor.ParceiroId)).EnsureSuccessStatusCode();

        var response = await TestAuthHelper.ApontarAsync(consultor.Cliente, projetoId);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Apontar_SemAlocacao_ShouldReturnBadRequest()
    {
        var (_, projetoId, consultor) = await ProjetoComConsultorAsync();

        var response = await TestAuthHelper.ApontarAsync(consultor.Cliente, projetoId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Apontar_ComAlocacaoInativada_ShouldReturnBadRequest()
    {
        var (admin, projetoId, consultor) = await ProjetoComConsultorAsync();
        var alocacao = await TestAuthHelper.AlocarAsync(admin, projetoId, consultor.ParceiroId);
        var alocacaoId = (await alocacao.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        (await admin.PatchAsync($"/api/projetos/{projetoId}/equipe/{alocacaoId}/inativar", null)).EnsureSuccessStatusCode();
        var response = await TestAuthHelper.ApontarAsync(consultor.Cliente, projetoId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Apontar_ComFuncaoAdministrativo_ShouldReturnBadRequest()
    {
        var (admin, projetoId, _) = await ProjetoComConsultorAsync();
        var administradorId = (await admin.GetFromJsonAsync<JsonElement>("/api/auth/me")).GetProperty("usuario").GetProperty("parceiroId").GetGuid();
        (await TestAuthHelper.AlocarAsync(admin, projetoId, administradorId)).EnsureSuccessStatusCode();

        var response = await TestAuthHelper.ApontarAsync(admin, projetoId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Apontar_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        var response = await TestAuthHelper.ApontarAsync(factory.CreateClient(), Guid.NewGuid());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task EndpointsDeApontamentoDeTerceiros_ShouldTerSidoRemovidos()
    {
        var (admin, projetoId, consultor) = await ProjetoComConsultorAsync();

        // A gestão consulta horas por Dashboard e Relatórios; ninguém mais aponta em nome de outra pessoa.
        var listar = await admin.GetAsync("/api/apontamentos");
        var criarParaOutro = await admin.PostAsJsonAsync("/api/apontamentos", new
        {
            parceiroId = consultor.ParceiroId,
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            projetoId,
            descricaoAtividade = "Em nome de outra pessoa",
            horasAlocadas = 4,
        });

        Assert.Equal(HttpStatusCode.NotFound, listar.StatusCode);
        Assert.False(criarParaOutro.IsSuccessStatusCode);
    }
}
