using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class ValidacaoTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task CadastrarOrganizacao_ComCnpjInvalido_ShouldReturnValidationProblem()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/cadastro", TestAuthHelper.CadastroRequest(cnpj: "00000000000000"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errors").TryGetProperty("Cnpj", out _));
    }

    [Fact]
    public async Task CadastrarOrganizacao_ComEmailSemDominio_ShouldReturnValidationProblem()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/cadastro", TestAuthHelper.CadastroRequest(emailOrganizacao: "invalido"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errors").TryGetProperty("Email", out _));
    }

    [Fact]
    public async Task AceitarConvite_ComCpfInvalido_ShouldReturnValidationProblem()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/convites/{new string('a', 64)}/aceitar-nova-conta", new
        {
            nome = "Fulano",
            cpf = "11111111111",
            senha = TestAuthHelper.Senha,
            confirmarSenha = TestAuthHelper.Senha,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errors").TryGetProperty("Cpf", out _));
    }

    [Fact]
    public async Task AtualizarMembro_ComCustoNegativo_ShouldReturnValidationProblem()
    {
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var response = await client.PutAsJsonAsync($"/api/equipe/{Guid.NewGuid()}", new
        {
            perfil = "Colaborador",
            funcao = "Desenvolvedor",
            tipoContrato = "CltPj8Horas",
            custoHora = -1,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errors").TryGetProperty("CustoHora", out _));
    }

    [Fact]
    public async Task Apontar_ComHorasAcimaDe24_ShouldReturnValidationProblem()
    {
        var (client, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var response = await client.PostAsJsonAsync("/api/me/apontamentos", new
        {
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
