using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class ValidacaoTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task CriarOrganizacao_ComCnpjInvalido_ShouldReturnValidationProblem()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/organizacoes", new
        {
            cnpj = "00000000000000",
            nome = "Action",
            razaoSocial = "Action Ltda",
            endereco = "Rua X",
            bairro = "Centro",
            cidade = "Sao Paulo",
            cep = "01000000",
            uf = "SP",
            email = "contato@action.com",
            telefone = "11987654321",
            percentualImposto = 10,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errors").TryGetProperty("Cnpj", out _));
    }

    [Fact]
    public async Task CriarOrganizacao_ComEmailSemDominio_ShouldReturnValidationProblem()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/organizacoes", new
        {
            cnpj = TestAuthHelper.ProximoCnpj(),
            nome = "Action",
            razaoSocial = "Action Ltda",
            endereco = "Rua X",
            bairro = "Centro",
            cidade = "Sao Paulo",
            cep = "01000000",
            uf = "SP",
            email = "invalido",
            telefone = "11987654321",
            percentualImposto = 10,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errors").TryGetProperty("Email", out _));
    }

    [Fact]
    public async Task CriarParceiro_ComCpfInvalido_ShouldReturnValidationProblem()
    {
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var response = await client.PostAsJsonAsync("/api/parceiros", new
        {
            nome = "Fulano",
            cpf = "11111111111",
            tipoContrato = 1,
            funcao = 4,
            custoHora = 50,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errors").TryGetProperty("Cpf", out _));
    }

    [Fact]
    public async Task CriarApontamento_ComHorasAcimaDe24_ShouldReturnValidationProblem()
    {
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var response = await client.PostAsJsonAsync("/api/apontamentos", new
        {
            parceiroId = Guid.NewGuid(),
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            projetoId = Guid.NewGuid(),
            descricaoAtividade = "Atividade",
            horasAlocadas = 30,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errors").TryGetProperty("HorasAlocadas", out _));
    }
}
