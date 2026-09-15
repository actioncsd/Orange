using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class IsolamentoTenantTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const int FuncaoDesenvolvedor = 4;
    private const int FuncaoGerente = 6;

    [Fact]
    public async Task ProjetosVinculados_ComoColaborador_ShouldListarOsProprios()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerenteId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoGerente);
        var consultorId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoDesenvolvedor);
        var projetoId = await TestAuthHelper.CriarProjetoAsync(admin, gerenteId);
        (await TestAuthHelper.CriarVinculoAsync(admin, projetoId, consultorId)).EnsureSuccessStatusCode();

        var colaborador = await ClienteColaboradorAsync(admin, consultorId);

        var response = await colaborador.GetAsync($"/api/parceiros/{consultorId}/projetos-vinculados");
        var projetos = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(projetoId, Assert.Single(projetos.EnumerateArray()).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task ProjetosVinculados_ComoColaboradorConsultandoOutroParceiro_ShouldReturnNotFound()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var consultorId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoDesenvolvedor);
        var outroParceiroId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoDesenvolvedor);

        var colaborador = await ClienteColaboradorAsync(admin, consultorId);

        var response = await colaborador.GetAsync($"/api/parceiros/{outroParceiroId}/projetos-vinculados");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ProjetosVinculados_ComoAdministradorDeOutraOrganizacao_ShouldReturnNotFound()
    {
        var (adminA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (adminB, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var parceiroDaOrganizacaoA = await TestAuthHelper.CriarParceiroAsync(adminA, FuncaoDesenvolvedor);

        var response = await adminB.GetAsync($"/api/parceiros/{parceiroDaOrganizacaoA}/projetos-vinculados");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CriarVinculo_ComParceiroDeOutraOrganizacao_ShouldReturnBadRequest()
    {
        var (adminA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (adminB, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var gerenteA = await TestAuthHelper.CriarParceiroAsync(adminA, FuncaoGerente);
        var projetoA = await TestAuthHelper.CriarProjetoAsync(adminA, gerenteA);
        var parceiroDaOrganizacaoB = await TestAuthHelper.CriarParceiroAsync(adminB, FuncaoDesenvolvedor);

        var response = await TestAuthHelper.CriarVinculoAsync(adminA, projetoA, parceiroDaOrganizacaoB);
        var planejamentos = await adminA.GetFromJsonAsync<JsonElement>($"/api/projetos/{projetoA}/planejamentos");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(planejamentos.EnumerateArray());
    }

    [Fact]
    public async Task RecursosDeProjetoDeOutraOrganizacao_ShouldFicarInacessiveis()
    {
        var (adminA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (adminB, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var gerenteA = await TestAuthHelper.CriarParceiroAsync(adminA, FuncaoGerente);
        var consultorA = await TestAuthHelper.CriarParceiroAsync(adminA, FuncaoDesenvolvedor);
        var projetoA = await TestAuthHelper.CriarProjetoAsync(adminA, gerenteA);
        var vinculo = await TestAuthHelper.CriarVinculoAsync(adminA, projetoA, consultorA);
        var planejamentoA = (await vinculo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        (await adminA.PostAsJsonAsync("/api/apontamentos", new
        {
            parceiroId = consultorA,
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            projetoId = projetoA,
            descricaoAtividade = "Atividade da organização A",
            horasAlocadas = 4,
        })).EnsureSuccessStatusCode();

        var planejamentos = await adminB.GetAsync($"/api/projetos/{projetoA}/planejamentos");
        var alterarPlanejamento = await adminB.PutAsJsonAsync($"/api/projetos/planejamentos/{planejamentoA}", new
        {
            quantidadeHorasParceiro = 1,
            custoHoraParceiroEspecifico = (decimal?)null,
        });
        var inativarProjeto = await adminB.PatchAsync($"/api/projetos/{projetoA}/inativar", null);
        var relatorio = await adminB.GetAsync($"/api/relatorios/projeto?projetoId={projetoA}");
        var apontamentos = await adminB.GetFromJsonAsync<JsonElement>($"/api/apontamentos?projetoId={projetoA}");
        var projetos = await adminB.GetFromJsonAsync<JsonElement>("/api/projetos");
        var parceiros = await adminB.GetFromJsonAsync<JsonElement>("/api/parceiros");

        Assert.Equal(HttpStatusCode.NotFound, planejamentos.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, alterarPlanejamento.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inativarProjeto.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, relatorio.StatusCode);
        Assert.Empty(apontamentos.EnumerateArray());
        Assert.Empty(projetos.EnumerateArray());
        Assert.DoesNotContain(parceiros.EnumerateArray(), p => p.GetProperty("id").GetGuid() is var id && (id == gerenteA || id == consultorA));

        var projetoContinuaAtivo = await adminA.GetFromJsonAsync<JsonElement>("/api/projetos");
        Assert.True(Assert.Single(projetoContinuaAtivo.EnumerateArray()).GetProperty("ativo").GetBoolean());
    }

    [Fact]
    public async Task CriarParceiro_ComMesmoCpf_ShouldPermitirEmOutraOrganizacaoEBloquearNaMesma()
    {
        var (adminA, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var (adminB, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var cpf = TestAuthHelper.ProximoCpf();
        var parceiro = new { nome = "Fulano", cpf, tipoContrato = 1, funcao = FuncaoDesenvolvedor, custoHora = 50 };

        (await adminA.PostAsJsonAsync("/api/parceiros", parceiro)).EnsureSuccessStatusCode();
        var outraOrganizacao = await adminB.PostAsJsonAsync("/api/parceiros", parceiro);
        var mesmaOrganizacao = await adminA.PostAsJsonAsync("/api/parceiros", parceiro);

        // A mesma pessoa pode ser membro de várias organizações, mas só uma vez em cada uma.
        Assert.Equal(HttpStatusCode.Created, outraOrganizacao.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, mesmaOrganizacao.StatusCode);
    }

    [Fact]
    public async Task ListarApontamentos_ComoColaborador_ShouldIgnorarParceiroInformadoNaQuery()
    {
        var (admin, _) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());
        var gerenteId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoGerente);
        var consultorId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoDesenvolvedor);
        var outroConsultorId = await TestAuthHelper.CriarParceiroAsync(admin, FuncaoDesenvolvedor);
        var projetoId = await TestAuthHelper.CriarProjetoAsync(admin, gerenteId);
        (await TestAuthHelper.CriarVinculoAsync(admin, projetoId, outroConsultorId)).EnsureSuccessStatusCode();

        var apontamento = await admin.PostAsJsonAsync("/api/apontamentos", new
        {
            parceiroId = outroConsultorId,
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            projetoId,
            descricaoAtividade = "Atividade de outro consultor",
            horasAlocadas = 4,
        });
        apontamento.EnsureSuccessStatusCode();

        var colaborador = await ClienteColaboradorAsync(admin, consultorId);

        var response = await colaborador.GetAsync($"/api/apontamentos?parceiroId={outroConsultorId}");
        var apontamentos = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(apontamentos.EnumerateArray());
    }

    private async Task<HttpClient> ClienteColaboradorAsync(HttpClient admin, Guid parceiroId)
    {
        var email = await TestAuthHelper.CriarAcessoColaboradorAsync(admin, parceiroId);

        var colaborador = factory.CreateClient();
        TestAuthHelper.AutenticarComo(colaborador, await TestAuthHelper.LoginAsync(colaborador, email, "SenhaForte123"));

        return colaborador;
    }
}
