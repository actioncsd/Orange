using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class OrganizacoesControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private static object ValidRequest() => new
    {
        cnpj = TestAuthHelper.ProximoCnpj(),
        nome = "Action Consultoria",
        razaoSocial = "Action Consultoria Ltda",
        endereco = "Rua das Flores, 100",
        bairro = "Centro",
        cidade = "São Paulo",
        cep = "01000000",
        uf = "SP",
        email = "contato@action.com",
        telefone = "11987654321",
        percentualImposto = 12.5,
    };

    [Fact]
    public async Task Create_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/organizacoes", ValidRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_ComoUsuarioAutenticado_ShouldCriarOrganizacaoETornarUsuarioAdministradorDela()
    {
        var (client, organizacaoOriginal) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var response = await client.PostAsJsonAsync("/api/organizacoes", ValidRequest());
        var novaOrganizacao = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var sessao = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        // A sessão continua na organização original; a nova aparece na lista para troca, com perfil Administrador.
        Assert.Equal(organizacaoOriginal, sessao.GetProperty("usuario").GetProperty("organizacaoId").GetGuid());
        var nova = Assert.Single(sessao.GetProperty("organizacoes").EnumerateArray(), o => o.GetProperty("id").GetGuid() == novaOrganizacao);
        Assert.Equal("Administrador", nova.GetProperty("perfil").GetString());
    }

    [Fact]
    public async Task Create_ComCnpjJaCadastrado_ShouldReturnBadRequest()
    {
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var request = ValidRequest();

        (await client.PostAsJsonAsync("/api/organizacoes", request)).EnsureSuccessStatusCode();
        var duplicada = await client.PostAsJsonAsync("/api/organizacoes", request);

        Assert.Equal(HttpStatusCode.BadRequest, duplicada.StatusCode);
    }

    [Fact]
    public async Task ListaDeTodasAsOrganizacoes_ShouldTerSaidoDaApiDeOrganizacoes()
    {
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        // A lista geral agora é exclusiva do backoffice (/api/plataforma/organizacoes).
        var response = await client.GetAsync("/api/organizacoes");

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Update_DeOutraOrganizacao_ShouldNaoAlterar()
    {
        var (clientA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (_, organizacaoB) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var response = await clientA.PutAsJsonAsync($"/api/organizacoes/{organizacaoB}", ValidRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAtual_AsAdministrador_ShouldReturnOnlyOwnOrganizacao()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var response = await client.GetAsync("/api/organizacoes/atual");
        var organizacao = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(organizacaoId, organizacao.GetProperty("id").GetGuid());
    }
}
