using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class IsolamentoTenantTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task AlocarNaEquipe_ComMembroDeOutraOrganizacao_ShouldReturnBadRequest()
    {
        var (adminA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (adminB, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var gerenteA = await TestAuthHelper.CriarGerenteAsync(factory, adminA);
        var projetoA = await TestAuthHelper.CriarProjetoAsync(adminA, gerenteA);
        var membroDaOrganizacaoB = await TestAuthHelper.CriarMembroAsync(factory, adminB);

        var response = await TestAuthHelper.AlocarAsync(adminA, projetoA, membroDaOrganizacaoB.ParceiroId);
        var equipe = await adminA.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoA}/equipe");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(equipe.EnumerateArray());
    }

    [Fact]
    public async Task RecursosDeProjetoDeOutraOrganizacao_ShouldFicarInacessiveis()
    {
        var (adminA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (adminB, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var gerenteA = await TestAuthHelper.CriarGerenteAsync(factory, adminA);
        var consultorA = await TestAuthHelper.CriarMembroAsync(factory, adminA);
        var projetoA = await TestAuthHelper.CriarProjetoAsync(adminA, gerenteA);
        var alocacao = await TestAuthHelper.AlocarAsync(adminA, projetoA, consultorA.ParceiroId);
        var alocacaoA = (await alocacao.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        (await TestAuthHelper.ApontarAsync(consultorA.Cliente, projetoA)).EnsureSuccessStatusCode();

        var projeto = await adminB.GetAsync($"/api/projetos/{projetoA}");
        var equipe = await adminB.GetAsync($"/api/projetos/{projetoA}/equipe");
        var disponiveis = await adminB.GetAsync($"/api/projetos/{projetoA}/equipe/disponiveis");
        var alterarAlocacao = await adminB.PutAsJsonAsync($"/api/projetos/{projetoA}/equipe/{alocacaoA}", new
        {
            quantidadeHorasParceiro = 1,
            custoHoraParceiroEspecifico = (decimal?)null,
        });
        var inativarProjeto = await adminB.PatchAsync($"/api/projetos/{projetoA}/inativar", null);
        var inativarMembro = await adminB.PatchAsync($"/api/equipe/{consultorA.ParceiroId}/inativar", null);
        var relatorio = await adminB.GetAsync($"/api/relatorios/projeto?projetoId={projetoA}");
        var relatorioDoConsultor = await adminB.GetAsync($"/api/relatorios/parceiro?parceiroId={consultorA.ParceiroId}");
        var projetos = await adminB.GetFromJsonAsync<JsonElement>("/api/projetos");
        var membros = await adminB.GetFromJsonAsync<JsonElement>("/api/equipe");

        Assert.Equal(HttpStatusCode.NotFound, projeto.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, equipe.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, disponiveis.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, alterarAlocacao.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inativarProjeto.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inativarMembro.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, relatorio.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, relatorioDoConsultor.StatusCode);
        Assert.Empty(projetos.EnumerateArray());
        Assert.DoesNotContain(membros.EnumerateArray(), m => m.GetProperty("id").GetGuid() is var id && (id == gerenteA || id == consultorA.ParceiroId));

        var equipeContinuaIntacta = await adminA.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoA}/equipe");
        var alocacaoIntacta = Assert.Single(equipeContinuaIntacta.EnumerateArray());
        Assert.Equal(100, alocacaoIntacta.GetProperty("quantidadeHorasParceiro").GetInt32());
        Assert.Equal(4m, alocacaoIntacta.GetProperty("horasApontadas").GetDecimal());
    }

    [Fact]
    public async Task MesmoCnpjDeContaECodigoDeProjeto_ShouldValerEmOutraOrganizacaoEBloquearNaMesma()
    {
        var (adminA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (adminB, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var cnpj = TestAuthHelper.ProximoCnpj();
        var codigo = TestAuthHelper.ProximoCodigoProjeto();

        var contaA = await TestAuthHelper.CriarContaAsync(adminA, cnpj);
        var contaB = await adminB.PostAsJsonAsync("/api/contas", TestAuthHelper.ContaRequest(cnpj));
        var contaRepetidaNaA = await adminA.PostAsJsonAsync("/api/contas", TestAuthHelper.ContaRequest(cnpj));

        var gerenteA = await TestAuthHelper.CriarGerenteAsync(factory, adminA);
        var gerenteB = await TestAuthHelper.CriarGerenteAsync(factory, adminB);
        var contaBId = (await contaB.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var (tipoA, tipoGerenteA) = await TestAuthHelper.ObterTiposAsync(adminA);
        var (tipoB, tipoGerenteB) = await TestAuthHelper.ObterTiposAsync(adminB);

        var projetoA = await adminA.PostAsJsonAsync("/api/projetos", TestAuthHelper.ProjetoRequest(contaA, gerenteA, tipoA, tipoGerenteA, codigo));
        var projetoB = await adminB.PostAsJsonAsync("/api/projetos", TestAuthHelper.ProjetoRequest(contaBId, gerenteB, tipoB, tipoGerenteB, codigo));
        var projetoRepetidoNaA = await adminA.PostAsJsonAsync("/api/projetos", TestAuthHelper.ProjetoRequest(contaA, gerenteA, tipoA, tipoGerenteA, codigo));

        // A mesma empresa pode ser cliente de várias organizações, mas só é cadastrada uma vez em cada uma.
        Assert.Equal(HttpStatusCode.Created, contaB.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, contaRepetidaNaA.StatusCode);
        Assert.Equal(HttpStatusCode.Created, projetoA.StatusCode);
        Assert.Equal(HttpStatusCode.Created, projetoB.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, projetoRepetidoNaA.StatusCode);
    }

    [Fact]
    public async Task Colaborador_ShouldNaoAcessarGestaoNemRelatorioDeOutraPessoa()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var colaborador = await TestAuthHelper.CriarMembroAsync(factory, admin, nome: "Colaboradora");
        var outro = await TestAuthHelper.CriarMembroAsync(factory, admin, nome: "Outra Pessoa");

        var projetos = await colaborador.Cliente.GetAsync("/api/projetos");
        var equipe = await colaborador.Cliente.GetAsync("/api/equipe");
        var relatorio = await colaborador.Cliente.GetFromJsonAsync<JsonElement>($"/api/relatorios/parceiro?parceiroId={outro.ParceiroId}");

        Assert.Equal(HttpStatusCode.Forbidden, projetos.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, equipe.StatusCode);
        // O parceiro informado é ignorado: o relatório é sempre o da própria pessoa.
        Assert.Equal("Colaboradora", relatorio.GetProperty("nomeParceiro").GetString());
    }
}
