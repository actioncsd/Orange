using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class ContasControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private async Task<JsonElement> CreateContaAsync(HttpClient client, Guid organizacaoId)
    {
        var response = await client.PostAsJsonAsync("/api/contas", new
        {

            cnpj = TestAuthHelper.ProximoCnpj(),
            nome = "Cliente Exemplo",
            razaoSocial = "Cliente Exemplo Ltda",
            endereco = "Av Principal, 200",
            bairro = "Jardins",
            cidade = "São Paulo",
            cep = "02000000",
            uf = "SP",
            email = "cliente@exemplo.com",
            telefone = "11912345678",
        });

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Create_ShouldStartAtivo()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var conta = await CreateContaAsync(client, organizacaoId);

        Assert.True(conta.GetProperty("ativo").GetBoolean());
    }

    [Fact]
    public async Task Inativar_ShouldSetAtivoFalse_AndSearchByAtivoShouldRespectFilter()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var conta = await CreateContaAsync(client, organizacaoId);
        var contaId = conta.GetProperty("id").GetGuid();

        var inativarResponse = await client.PatchAsync($"/api/contas/{contaId}/inativar", null);
        Assert.Equal(HttpStatusCode.OK, inativarResponse.StatusCode);

        var somenteAtivas = await client.GetFromJsonAsync<JsonElement>($"/api/contas?organizacaoId={organizacaoId}&ativo=true");
        Assert.DoesNotContain(somenteAtivas.EnumerateArray(), c => c.GetProperty("id").GetGuid() == contaId);

        var somenteInativas = await client.GetFromJsonAsync<JsonElement>($"/api/contas?organizacaoId={organizacaoId}&ativo=false");
        Assert.Contains(somenteInativas.EnumerateArray(), c => c.GetProperty("id").GetGuid() == contaId);
    }

    [Fact]
    public async Task Update_ShouldChangeFields()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var conta = await CreateContaAsync(client, organizacaoId);
        var contaId = conta.GetProperty("id").GetGuid();

        var response = await client.PutAsJsonAsync($"/api/contas/{contaId}", new
        {
            nome = "Novo Nome",
            razaoSocial = "Nova Razão Social",
            endereco = "Rua Nova, 100",
            bairro = "Centro",
            cidade = "Rio de Janeiro",
            cep = "20000000",
            uf = "RJ",
            email = "novo@exemplo.com",
            telefone = "21987654321",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var atualizado = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Novo Nome", atualizado.GetProperty("nome").GetString());
        Assert.Equal("RJ", atualizado.GetProperty("uf").GetString());
    }

    [Fact]
    public async Task GetAll_WithBusca_ShouldFilterByNome()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        await CreateContaAsync(client, organizacaoId);

        var resultado = await client.GetFromJsonAsync<JsonElement>($"/api/contas?organizacaoId={organizacaoId}&busca=Cliente");

        Assert.True(resultado.GetArrayLength() > 0);
    }
}
