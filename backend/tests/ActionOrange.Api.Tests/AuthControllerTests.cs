using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class AuthControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnOk()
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
    public async Task LoginProtectedEndpoint_WithSessionFromDifferentRole_ShouldRespectAuthorization()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var colaborador = await TestAuthHelper.CriarMembroAsync(factory, admin);

        var tentativaAlterarEquipe = await colaborador.Cliente.PutAsJsonAsync($"/api/equipe/{colaborador.ParceiroId}", new
        {
            perfil = "Administrador",
            funcao = "Desenvolvedor",
            tipoContrato = "CltPj8Horas",
            custoHora = 999,
        });
        var tentativaCriarConta = await colaborador.Cliente.PostAsJsonAsync("/api/contas", TestAuthHelper.ContaRequest());

        Assert.Equal(HttpStatusCode.Forbidden, tentativaAlterarEquipe.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, tentativaCriarConta.StatusCode);
    }
}
