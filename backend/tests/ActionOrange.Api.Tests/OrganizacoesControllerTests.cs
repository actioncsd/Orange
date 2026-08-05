using System.Net;
using System.Net.Http.Json;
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
    public async Task Create_WithValidData_ShouldReturnCreated_WithoutAuthentication()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/organizacoes", ValidRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithInvalidCnpj_ShouldReturnBadRequest()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/organizacoes", new
        {
            cnpj = "123",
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
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/organizacoes");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_AsAdministrador_ShouldReturnForbidden()
    {
        // Listar TODAS as organizações é exclusivo do AdminGeral (cross-tenant).
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var response = await client.GetAsync("/api/organizacoes");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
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
