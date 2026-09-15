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

    public static object CadastroRequest(string? cnpj = null, string? emailOrganizacao = null, string? emailAdministrador = null, string senha = "SenhaForte123") => new
    {
        cnpj = cnpj ?? ProximoCnpj(),
        nome = "Action Consultoria",
        razaoSocial = "Action Consultoria Ltda",
        endereco = "Rua das Flores 100",
        bairro = "Centro",
        cidade = "Sao Paulo",
        cep = "01000000",
        uf = "SP",
        email = emailOrganizacao ?? "contato@action.com",
        telefone = "11987654321",
        percentualImposto = 10,
        nomeAdministrador = "Administrador",
        emailAdministrador = emailAdministrador ?? ProximoEmail(),
        senha,
    };

    public static async Task<(Guid OrganizacaoId, Guid UsuarioId, string Email, string Senha)> CriarOrganizacaoComAdministradorAsync(HttpClient client, string senha = "SenhaForte123")
    {
        var email = ProximoEmail();

        var response = await client.PostAsJsonAsync("/api/auth/cadastro", CadastroRequest(emailAdministrador: email, senha: senha));
        response.EnsureSuccessStatusCode();
        GuardarTokenCsrf(client, response);

        var resultado = await response.Content.ReadFromJsonAsync<JsonElement>();
        var organizacaoId = resultado.GetProperty("organizacao").GetProperty("id").GetGuid();
        var usuarioId = resultado.GetProperty("administrador").GetProperty("id").GetGuid();

        return (organizacaoId, usuarioId, email, senha);
    }

    public static async Task<Guid> CriarParceiroAsync(HttpClient client, int funcao)
    {
        var response = await client.PostAsJsonAsync("/api/parceiros", new
        {
            nome = "Fulano de Tal",
            cpf = ProximoCpf(),
            tipoContrato = 1,
            funcao,
            custoHora = 50,
        });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public static async Task<Guid> CriarProjetoAsync(HttpClient client, Guid gerenteId)
    {
        var contaResponse = await client.PostAsJsonAsync("/api/contas", new
        {
            cnpj = ProximoCnpj(),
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
        contaResponse.EnsureSuccessStatusCode();
        var contaId = (await contaResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var projetoResponse = await client.PostAsJsonAsync("/api/projetos", new
        {
            contaId,
            codigoProjeto = $"P{Interlocked.Increment(ref _sequencial):0000}",
            nome = "Projeto Piloto",
            descricao = "Implantação do sistema de apontamento",
            gerenteResponsavelId = gerenteId,
            tipoProjeto = 2,
            custoComercialPlanejado = 10000,
            valorVenda = 20000,
        });
        projetoResponse.EnsureSuccessStatusCode();

        return (await projetoResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public static Task<HttpResponseMessage> CriarVinculoAsync(HttpClient client, Guid projetoId, Guid parceiroId)
        => client.PostAsJsonAsync($"/api/projetos/{projetoId}/planejamentos", new
        {
            parceiroId,
            quantidadeHorasParceiro = 100,
            custoHoraParceiroEspecifico = (decimal?)null,
        });

    public static async Task<string> CriarAcessoColaboradorAsync(HttpClient clientAdministrador, Guid parceiroId, string senha = "SenhaForte123")
    {
        var email = ProximoEmail();

        var response = await clientAdministrador.PostAsJsonAsync("/api/usuarios", new
        {
            parceiroId,
            nome = "Colaborador",
            email,
            senha,
            perfil = 3,
        });
        response.EnsureSuccessStatusCode();

        return email;
    }

    /// <summary>Entra com e-mail e senha: o cookie fica no cliente e o token CSRF da nova sessão vai para os cabeçalhos.</summary>
    public static async Task<JsonElement> LoginAsync(HttpClient client, string email, string senha)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });
        response.EnsureSuccessStatusCode();
        GuardarTokenCsrf(client, response);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static async Task<(HttpClient Client, Guid OrganizacaoId)> ClienteAutenticadoComoAdministradorAsync(HttpClient client)
    {
        var (organizacaoId, _, email, senha) = await CriarOrganizacaoComAdministradorAsync(client);
        await LoginAsync(client, email, senha);
        return (client, organizacaoId);
    }

    /// <summary>Guarda o token antiforgery reemitido pela API (ele muda sempre que a identidade da sessão muda).</summary>
    public static void GuardarTokenCsrf(HttpClient client, HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues(CabecalhoCsrf, out var valores))
            return;

        client.DefaultRequestHeaders.Remove(CabecalhoCsrf);
        client.DefaultRequestHeaders.Add(CabecalhoCsrf, valores.First());
    }

    public const string CabecalhoCsrf = "X-XSRF-TOKEN";
}
