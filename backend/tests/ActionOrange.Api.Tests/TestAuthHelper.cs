using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;

namespace ActionOrange.Api.Tests;

public static class TestAuthHelper
{
    private static int _sequencial;

    public static string ProximoCnpj() => GerarCnpjValido($"1234{Interlocked.Increment(ref _sequencial):00000000}");
    public static string ProximoCpf() => GerarCpfValido($"12345{Interlocked.Increment(ref _sequencial):0000}");
    public static string ProximoEmail() => $"user{Interlocked.Increment(ref _sequencial)}@action.com";

    private static string GerarCpfValido(string base9)
    {
        var digitos = base9.Select(c => c - '0').ToArray();

        var dv1 = CalcularDv(digitos, [10, 9, 8, 7, 6, 5, 4, 3, 2]);
        var dv2 = CalcularDv([.. digitos, dv1], [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);

        return $"{base9}{dv1}{dv2}";
    }

    private static string GerarCnpjValido(string base12)
    {
        var digitos = base12.Select(c => c - '0').ToArray();

        var dv1 = CalcularDv(digitos, [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
        var dv2 = CalcularDv([.. digitos, dv1], [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);

        return $"{base12}{dv1}{dv2}";
    }

    private static int CalcularDv(int[] valores, int[] pesos)
    {
        var soma = valores.Select((v, i) => v * pesos[i]).Sum();
        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    public static async Task<(Guid OrganizacaoId, Guid UsuarioId, string Email, string Senha)> CriarOrganizacaoComAdministradorAsync(HttpClient client, string senha = "SenhaForte123")
    {
        var orgResponse = await client.PostAsJsonAsync("/api/organizacoes", new
        {
            cnpj = ProximoCnpj(),
            nome = "Action Consultoria",
            razaoSocial = "Action Consultoria Ltda",
            endereco = "Rua das Flores 100",
            bairro = "Centro",
            cidade = "Sao Paulo",
            cep = "01000000",
            uf = "SP",
            email = "contato@action.com",
            telefone = "11987654321",
            percentualImposto = 10,
        });

        var org = await orgResponse.Content.ReadFromJsonAsync<JsonElement>();
        var organizacaoId = org.GetProperty("id").GetGuid();
        var email = ProximoEmail();

        var adminResponse = await client.PostAsJsonAsync("/api/auth/registrar-administrador", new
        {
            organizacaoId,
            nome = "Administrador Geral",
            email,
            senha,
        });

        var admin = await adminResponse.Content.ReadFromJsonAsync<JsonElement>();
        var usuarioId = admin.GetProperty("id").GetGuid();

        return (organizacaoId, usuarioId, email, senha);
    }

    public static async Task<string> LoginAsync(HttpClient client, string email, string senha)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });
        var resultado = await response.Content.ReadFromJsonAsync<JsonElement>();
        return resultado.GetProperty("token").GetString()!;
    }

    public static async Task<(HttpClient Client, Guid OrganizacaoId)> ClienteAutenticadoComoAdministradorAsync(HttpClient client)
    {
        var (organizacaoId, _, email, senha) = await CriarOrganizacaoComAdministradorAsync(client);
        var token = await LoginAsync(client, email, senha);
        AutenticarComo(client, token);
        return (client, organizacaoId);
    }

    public static void AutenticarComo(HttpClient client, string token)
        => client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
}
