using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class AuthControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnToken()
    {
        var client = factory.CreateClient();
        var (_, _, email, senha) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(client);

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldReturnUnauthorized()
    {
        var client = factory.CreateClient();
        var (_, _, email, _) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(client);

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, senha = "SenhaErrada123" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Cadastro_ComDadosValidos_ShouldCriarOrganizacaoEAdministradorQueConsegueEntrar()
    {
        var client = factory.CreateClient();
        var email = TestAuthHelper.ProximoEmail();

        var response = await client.PostAsJsonAsync("/api/auth/cadastro", TestAuthHelper.CadastroRequest(emailAdministrador: email));
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, senha = "SenhaForte123" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Cadastro_ComEmailDeAdministradorJaCadastrado_ShouldReturnBadRequest()
    {
        var client = factory.CreateClient();
        var (_, _, email, _) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(client);

        var response = await client.PostAsJsonAsync("/api/auth/cadastro", TestAuthHelper.CadastroRequest(emailAdministrador: email));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Cadastro_ComCnpjJaCadastrado_ShouldReturnBadRequest()
    {
        var client = factory.CreateClient();
        var cnpj = TestAuthHelper.ProximoCnpj();
        await client.PostAsJsonAsync("/api/auth/cadastro", TestAuthHelper.CadastroRequest(cnpj: cnpj));

        var response = await client.PostAsJsonAsync("/api/auth/cadastro", TestAuthHelper.CadastroRequest(cnpj: cnpj));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegistrarAdministrador_EndpointRemovido_ShouldNotAllowTomarOrganizacao()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/registrar-administrador", new
        {
            organizacaoId = Guid.NewGuid(),
            nome = "Invasor",
            email = TestAuthHelper.ProximoEmail(),
            senha = "SenhaForte123",
        });

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task LoginProtectedEndpoint_WithTokenFromDifferentRole_ShouldRespectAuthorization()
    {
        var client = factory.CreateClient();
        var (organizacaoId, _, email, senha) = await TestAuthHelper.CriarOrganizacaoComAdministradorAsync(client);
        var token = await TestAuthHelper.LoginAsync(client, email, senha);
        TestAuthHelper.AutenticarComo(client, token);

        var parceiroResponse = await client.PostAsJsonAsync("/api/parceiros", new
        {
            organizacaoId,
            nome = "Colaborador Um",
            cpf = TestAuthHelper.ProximoCpf(),
            tipoContrato = 1,
            funcao = 4,
            custoHora = 40,
        });
        var parceiro = await parceiroResponse.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var parceiroId = parceiro.GetProperty("id").GetGuid();

        var colaboradorEmail = TestAuthHelper.ProximoEmail();
        var usuarioResponse = await client.PostAsJsonAsync("/api/usuarios", new
        {
            organizacaoId,
            parceiroId,
            nome = "Colaborador Um",
            email = colaboradorEmail,
            senha = "SenhaForte123",
            perfil = 3,
        });
        Assert.Equal(HttpStatusCode.Created, usuarioResponse.StatusCode);

        var colaboradorToken = await TestAuthHelper.LoginAsync(client, colaboradorEmail, "SenhaForte123");
        TestAuthHelper.AutenticarComo(client, colaboradorToken);

        var tentativaCriarParceiro = await client.PostAsJsonAsync("/api/parceiros", new
        {
            organizacaoId,
            nome = "Outro",
            cpf = TestAuthHelper.ProximoCpf(),
            tipoContrato = 1,
            funcao = 4,
            custoHora = 40,
        });

        Assert.Equal(HttpStatusCode.Forbidden, tentativaCriarParceiro.StatusCode);
    }
}
