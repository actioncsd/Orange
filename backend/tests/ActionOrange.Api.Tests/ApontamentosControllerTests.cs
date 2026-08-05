using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ActionOrange.Api.Tests;

public class ApontamentosControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private async Task<JsonElement> CreateParceiroAsync(HttpClient client, Guid organizacaoId, int funcao)
    {
        var response = await client.PostAsJsonAsync("/api/parceiros", new
        {

            nome = "Fulano de Tal",
            cpf = TestAuthHelper.ProximoCpf(),
            tipoContrato = 1,
            funcao,
            custoHora = 50,
        });

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> CreateContaAsync(HttpClient client, Guid organizacaoId)
    {
        var response = await client.PostAsJsonAsync("/api/contas", new
        {

            cnpj = TestAuthHelper.ProximoCnpj(),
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

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> CreateProjetoAsync(HttpClient client, Guid contaId, Guid gerenteId)
    {
        var response = await client.PostAsJsonAsync("/api/projetos", new
        {
            contaId,
            codigoProjeto = $"PACT{TestAuthHelper.ProximoCpf()[..4]}",
            nome = "Projeto Piloto",
            descricao = "Implantação do sistema de apontamento",
            gerenteResponsavelId = gerenteId,
            tipoProjeto = 2,
            custoComercialPlanejado = 10000,
            valorVenda = 20000,
        });

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<Guid> CriarVinculoAsync(HttpClient client, Guid projetoId, Guid parceiroId)
    {
        var response = await client.PostAsJsonAsync($"/api/projetos/{projetoId}/planejamentos", new
        {
            parceiroId,
            quantidadeHorasParceiro = 100,
            custoHoraParceiroEspecifico = (decimal?)null,
        });

        var planejamento = await response.Content.ReadFromJsonAsync<JsonElement>();
        return planejamento.GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Create_ComVinculoAtivo_ShouldReturnCreated()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var gerente = await CreateParceiroAsync(client, organizacaoId, funcao: 6);
        var gerenteId = gerente.GetProperty("id").GetGuid();

        var consultor = await CreateParceiroAsync(client, organizacaoId, funcao: 4);
        var consultorId = consultor.GetProperty("id").GetGuid();

        var conta = await CreateContaAsync(client, organizacaoId);
        var contaId = conta.GetProperty("id").GetGuid();

        var projeto = await CreateProjetoAsync(client, contaId, gerenteId);
        var projetoId = projeto.GetProperty("id").GetGuid();

        await CriarVinculoAsync(client, projetoId, consultorId);

        var response = await client.PostAsJsonAsync("/api/apontamentos", new
        {
            parceiroId = consultorId,
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            projetoId,
            descricaoAtividade = "Levantamento de requisitos",
            horasAlocadas = 4,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Create_SemVinculo_ShouldReturnBadRequest()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var gerente = await CreateParceiroAsync(client, organizacaoId, funcao: 6);
        var consultor = await CreateParceiroAsync(client, organizacaoId, funcao: 4);
        var conta = await CreateContaAsync(client, organizacaoId);
        var projeto = await CreateProjetoAsync(client, conta.GetProperty("id").GetGuid(), gerente.GetProperty("id").GetGuid());

        // Nenhum planejamento criado: o parceiro não tem vínculo com o projeto.
        var response = await client.PostAsJsonAsync("/api/apontamentos", new
        {
            parceiroId = consultor.GetProperty("id").GetGuid(),
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            projetoId = projeto.GetProperty("id").GetGuid(),
            descricaoAtividade = "Levantamento de requisitos",
            horasAlocadas = 4,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ComVinculoInativado_ShouldReturnBadRequest()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var gerente = await CreateParceiroAsync(client, organizacaoId, funcao: 6);
        var consultor = await CreateParceiroAsync(client, organizacaoId, funcao: 4);
        var consultorId = consultor.GetProperty("id").GetGuid();
        var conta = await CreateContaAsync(client, organizacaoId);
        var projeto = await CreateProjetoAsync(client, conta.GetProperty("id").GetGuid(), gerente.GetProperty("id").GetGuid());
        var projetoId = projeto.GetProperty("id").GetGuid();

        var planejamentoId = await CriarVinculoAsync(client, projetoId, consultorId);
        await client.PatchAsync($"/api/projetos/planejamentos/{planejamentoId}/inativar", null);

        var response = await client.PostAsJsonAsync("/api/apontamentos", new
        {
            parceiroId = consultorId,
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            projetoId,
            descricaoAtividade = "Levantamento de requisitos",
            horasAlocadas = 4,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_QuandoParceiroEhAdministrativo_ShouldReturnBadRequest()
    {
        var (client, organizacaoId) = await TestAuthHelper.ClienteAutenticadoComoAdministradorAsync(factory.CreateClient());

        var administrativo = await CreateParceiroAsync(client, organizacaoId, funcao: 1);
        var administrativoId = administrativo.GetProperty("id").GetGuid();

        var response = await client.PostAsJsonAsync("/api/apontamentos", new
        {
            parceiroId = administrativoId,
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            projetoId = Guid.NewGuid(),
            descricaoAtividade = "Atividade qualquer",
            horasAlocadas = 4,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/apontamentos", new
        {
            parceiroId = Guid.NewGuid(),
            dataApontamento = DateOnly.FromDateTime(DateTime.UtcNow),
            projetoId = Guid.NewGuid(),
            descricaoAtividade = "Atividade qualquer",
            horasAlocadas = 4,
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
