using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.Extensions.DependencyInjection;

namespace ActionOrange.Api.Tests;

/// <summary>Membro criado pelo fluxo real (convite + aceite), com a sessão já aberta no próprio cliente.</summary>
public record MembroDeTeste(Guid ParceiroId, Guid UsuarioId, string Email, HttpClient Cliente);

public static class TestAuthHelper
{
    public const string Senha = "SenhaForte123";

    private static int _sequencial;

    public static string ProximoCnpj() => GerarCnpjValido($"1234{Interlocked.Increment(ref _sequencial):00000000}");
    public static string ProximoCpf() => GerarCpfValido($"12345{Interlocked.Increment(ref _sequencial):0000}");
    public static string ProximoEmail() => $"user{Interlocked.Increment(ref _sequencial)}@action.com";
    public static string ProximoCodigoProjeto() => $"P{Interlocked.Increment(ref _sequencial):0000}";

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

    public static object CadastroRequest(string? cnpj = null, string? emailOrganizacao = null, string? emailAdministrador = null, string senha = Senha) => new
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

    public static async Task<(Guid OrganizacaoId, Guid UsuarioId, string Email, string Senha)> CriarOrganizacaoComAdministradorAsync(HttpClient client, string senha = Senha)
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

    public static async Task<(HttpClient Client, Guid OrganizacaoId)> ClienteAutenticadoComoAdministradorAsync(HttpClient client)
    {
        var (organizacaoId, _, email, senha) = await CriarOrganizacaoComAdministradorAsync(client);
        await LoginAsync(client, email, senha);
        return (client, organizacaoId);
    }

    public static Task<HttpResponseMessage> ConvidarAsync(
        HttpClient client, string email, string funcao = "Desenvolvedor", string perfil = "Colaborador",
        Guid? projetoId = null, Guid? parceiroExistenteId = null, decimal custoHora = 50)
        => client.PostAsJsonAsync("/api/convites", new
        {
            email,
            perfil,
            funcao,
            tipoContrato = "CltPj8Horas",
            custoHora,
            projetoId,
            horasPlanejadas = projetoId is null ? (int?)null : 40,
            custoHoraEspecifico = (decimal?)null,
            parceiroExistenteId,
        });

    /// <summary>Aceita o último convite enviado ao e-mail criando a conta; a sessão fica aberta no cliente retornado.</summary>
    public static async Task<(HttpClient Cliente, JsonElement Sessao)> AceitarComNovaContaAsync(
        CustomWebApplicationFactory factory, string email, string? cpf = null, string nome = "Pessoa Convidada")
    {
        var client = factory.CreateClient();
        var token = factory.Emails.UltimoTokenPara(email);

        var response = await client.PostAsJsonAsync($"/api/convites/{token}/aceitar-nova-conta", new
        {
            nome,
            cpf = cpf ?? ProximoCpf(),
            senha = Senha,
            confirmarSenha = Senha,
        });
        response.EnsureSuccessStatusCode();
        GuardarTokenCsrf(client, response);

        return (client, await response.Content.ReadFromJsonAsync<JsonElement>());
    }

    /// <summary>Convida e aceita: é o único caminho para alguém entrar na organização.</summary>
    public static async Task<MembroDeTeste> CriarMembroAsync(
        CustomWebApplicationFactory factory, HttpClient admin, string funcao = "Desenvolvedor", string perfil = "Colaborador",
        string nome = "Pessoa Convidada")
    {
        var email = ProximoEmail();
        (await ConvidarAsync(admin, email, funcao, perfil)).EnsureSuccessStatusCode();

        var (cliente, sessao) = await AceitarComNovaContaAsync(factory, email, nome: nome);
        var usuario = sessao.GetProperty("usuario");

        return new MembroDeTeste(usuario.GetProperty("parceiroId").GetGuid(), usuario.GetProperty("id").GetGuid(), email, cliente);
    }

    public static async Task<Guid> CriarGerenteAsync(CustomWebApplicationFactory factory, HttpClient admin)
        => (await CriarMembroAsync(factory, admin, funcao: "GerenteDeProjetos", nome: "Gerente de Projetos")).ParceiroId;

    /// <summary>Parceiro cadastrado antes da Fase 4, sem login: só existe no banco e entra na organização por convite.</summary>
    public static async Task<Guid> CriarParceiroLegadoAsync(CustomWebApplicationFactory factory, Guid organizacaoId, string cpf)
    {
        using var scope = factory.Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var legado = Parceiro.Create(organizacaoId, "Parceiro Legado", cpf, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 50m);
        contexto.Parceiros.Add(legado);
        await contexto.SaveChangesAsync();

        return legado.Id;
    }

    public static async Task<Guid> CriarContaAsync(HttpClient client, string? cnpj = null)
    {
        var response = await client.PostAsJsonAsync("/api/contas", ContaRequest(cnpj));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public static object ContaRequest(string? cnpj = null) => new
    {
        cnpj = cnpj ?? ProximoCnpj(),
        nome = "Cliente Exemplo",
        razaoSocial = "Cliente Exemplo Ltda",
        endereco = "Av Principal, 200",
        bairro = "Jardins",
        cidade = "São Paulo",
        cep = "02000000",
        uf = "SP",
        email = "cliente@exemplo.com",
        telefone = "11912345678",
    };

    public static async Task<(Guid TipoDeProjetoId, Guid TipoGerenteId)> ObterTiposAsync(HttpClient client, bool controlaCustoEVenda = true)
    {
        var existentes = await client.GetFromJsonAsync<JsonElement>("/api/configuracoes/tipos-projeto");

        if (existentes.GetArrayLength() > 0)
        {
            var primeiro = existentes[0];
            return (primeiro.GetProperty("id").GetGuid(), primeiro.GetProperty("gerentes")[0].GetProperty("tipoGerenteId").GetGuid());
        }

        var tipoGerente = await client.PostAsJsonAsync("/api/configuracoes/tipos-gerente", new { nome = "Gerente de Projeto" });
        tipoGerente.EnsureSuccessStatusCode();
        var tipoGerenteId = (await tipoGerente.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var tipoDeProjeto = await client.PostAsJsonAsync("/api/configuracoes/tipos-projeto", new
        {
            nome = "Projeto Fechado",
            sigla = "PF",
            controlaCustoEVenda,
            gerentes = new[] { new { tipoGerenteId, obrigatorio = true } },
        });
        tipoDeProjeto.EnsureSuccessStatusCode();

        return ((await tipoDeProjeto.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(), tipoGerenteId);
    }

    public static object ProjetoRequest(Guid contaId, Guid gerenteId, Guid tipoDeProjetoId, Guid tipoGerenteId, string? codigo = null) => new
    {
        contaId,
        codigoProjeto = codigo ?? ProximoCodigoProjeto(),
        nome = "Projeto Piloto",
        descricao = "Implantação do sistema de apontamento",
        tipoDeProjetoId,
        codigoProposta = (string?)null,
        custoComercialPlanejado = 10000,
        valorVenda = 20000,
        gerentes = new[] { new { tipoGerenteId, parceiroId = gerenteId } },
    };

    public static async Task<Guid> CriarProjetoAsync(HttpClient client, Guid gerenteId)
    {
        var contaId = await CriarContaAsync(client);
        var (tipoDeProjetoId, tipoGerenteId) = await ObterTiposAsync(client);

        var response = await client.PostAsJsonAsync("/api/projetos", ProjetoRequest(contaId, gerenteId, tipoDeProjetoId, tipoGerenteId));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public static Task<HttpResponseMessage> AlocarAsync(HttpClient client, Guid projetoId, Guid parceiroId, int horas = 100)
        => client.PostAsJsonAsync($"/api/projetos/{projetoId}/equipe", new
        {
            parceiroId,
            quantidadeHorasParceiro = horas,
            custoHoraParceiroEspecifico = (decimal?)null,
        });

    public static Task<HttpResponseMessage> ApontarAsync(HttpClient client, Guid projetoId, decimal horas = 4)
        => client.PostAsJsonAsync("/api/me/apontamentos", new
        {
            projetoId,
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            descricaoAtividade = "Atividade do projeto",
            horasAlocadas = horas,
        });

    /// <summary>Entra com e-mail e senha: o cookie fica no cliente e o token CSRF da nova sessão vai para os cabeçalhos.</summary>
    public static async Task<JsonElement> LoginAsync(HttpClient client, string email, string senha = Senha)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });
        response.EnsureSuccessStatusCode();
        GuardarTokenCsrf(client, response);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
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
