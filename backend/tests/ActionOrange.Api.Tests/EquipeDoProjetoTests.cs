using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

/// <summary>Equipe do projeto: Administrador gerencia qualquer projeto; o Gestor, só os projetos em que é o gerente responsável.</summary>
public class EquipeDoProjetoTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task Gestor_ShouldGerenciarSomenteAEquipeDoProjetoQueGerencia()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gestor = await TestAuthHelper.CriarMembroAsync(factory, admin, funcao: "GerenteDeProjetos", perfil: "Gestor", nome: "Gestora");
        var outroGerenteId = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var projetoDoGestor = await TestAuthHelper.CriarProjetoAsync(admin, gestor.ParceiroId);
        var projetoDeOutro = await TestAuthHelper.CriarProjetoAsync(admin, outroGerenteId);
        var consultor = await TestAuthHelper.CriarMembroAsync(factory, admin, nome: "Consultor");

        var projetosVisiveis = await gestor.Cliente.GetFromJsonAsync<JsonElement>("/api/projetos");
        var detalhe = await gestor.Cliente.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoDoGestor}");
        var disponiveis = await gestor.Cliente.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoDoGestor}/equipe/disponiveis");
        var alocar = await TestAuthHelper.AlocarAsync(gestor.Cliente, projetoDoGestor, consultor.ParceiroId, horas: 60);

        var equipeDeOutro = await gestor.Cliente.GetAsync($"/api/projetos/{projetoDeOutro}/equipe");
        var alocarEmOutro = await TestAuthHelper.AlocarAsync(gestor.Cliente, projetoDeOutro, consultor.ParceiroId);
        var detalheDeOutro = await gestor.Cliente.GetAsync($"/api/projetos/{projetoDeOutro}");
        var editarCadastro = await gestor.Cliente.PatchAsync($"/api/projetos/{projetoDoGestor}/inativar", null);
        var equipeDaOrganizacao = await gestor.Cliente.GetAsync("/api/equipe");

        Assert.Equal(projetoDoGestor, Assert.Single(projetosVisiveis.EnumerateArray()).GetProperty("id").GetGuid());
        Assert.False(detalhe.GetProperty("podeEditarCadastro").GetBoolean());
        Assert.Equal("Gestora", detalhe.GetProperty("gerenteNome").GetString());
        Assert.Contains(disponiveis.EnumerateArray(), m => m.GetProperty("id").GetGuid() == consultor.ParceiroId);
        Assert.Equal(HttpStatusCode.Created, alocar.StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, equipeDeOutro.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, alocarEmOutro.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, detalheDeOutro.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, editarCadastro.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, equipeDaOrganizacao.StatusCode);

        // O consultor alocado pelo Gestor já aponta no projeto.
        Assert.Equal(HttpStatusCode.Created, (await TestAuthHelper.ApontarAsync(consultor.Cliente, projetoDoGestor, 2)).StatusCode);
    }

    [Fact]
    public async Task EditarInativarEReativarAlocacao_ShouldRefletirNaEquipeENaMinhaArea()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerenteId = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var projetoId = await TestAuthHelper.CriarProjetoAsync(admin, gerenteId);
        var consultor = await TestAuthHelper.CriarMembroAsync(factory, admin);
        var alocacao = await TestAuthHelper.AlocarAsync(admin, projetoId, consultor.ParceiroId);
        var alocacaoId = (await alocacao.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var editar = await admin.PutAsJsonAsync($"/api/projetos/{projetoId}/equipe/{alocacaoId}", new
        {
            quantidadeHorasParceiro = 20,
            custoHoraParceiroEspecifico = 90m,
        });
        var editada = await editar.Content.ReadFromJsonAsync<JsonElement>();
        var duplicada = await TestAuthHelper.AlocarAsync(admin, projetoId, consultor.ParceiroId);

        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        Assert.Equal(90m, editada.GetProperty("custoHoraEfetivo").GetDecimal());
        Assert.Equal(1800m, editada.GetProperty("custoParceiroProjeto").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, duplicada.StatusCode);
        Assert.DoesNotContain((await admin.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoId}/equipe/disponiveis"))
            .EnumerateArray(), m => m.GetProperty("id").GetGuid() == consultor.ParceiroId);

        (await admin.PatchAsync($"/api/projetos/{projetoId}/equipe/{alocacaoId}/inativar", null)).EnsureSuccessStatusCode();
        Assert.Empty((await consultor.Cliente.GetFromJsonAsync<JsonElement>("/api/me/projetos")).EnumerateArray());

        (await admin.PatchAsync($"/api/projetos/{projetoId}/equipe/{alocacaoId}/ativar", null)).EnsureSuccessStatusCode();
        var meusProjetos = await consultor.Cliente.GetFromJsonAsync<JsonElement>("/api/me/projetos");
        Assert.Equal(20, Assert.Single(meusProjetos.EnumerateArray()).GetProperty("horasPlanejadas").GetInt32());
    }

    [Fact]
    public async Task AlocarParceiroLegadoSemAcesso_ShouldPedirConvite()
    {
        var (admin, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerenteId = await TestAuthHelper.CriarGerenteAsync(factory, admin);
        var projetoId = await TestAuthHelper.CriarProjetoAsync(admin, gerenteId);
        var legadoId = await TestAuthHelper.CriarParceiroLegadoAsync(factory, organizacaoId, TestAuthHelper.ProximoCpf());

        var response = await TestAuthHelper.AlocarAsync(admin, projetoId, legadoId);
        var erro = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("convite", erro.GetProperty("error").GetString(), StringComparison.OrdinalIgnoreCase);
    }
}
