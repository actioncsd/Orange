using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.ValueObjects;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ActionOrange.Infrastructure.Adapters.Startup;

/// <summary>
/// Cria duas organizações de demonstração completas (conta, projeto, alocação e apontamentos) com dois acessos:
/// Camila (Administradora nas duas) e Bruno (Colaborador na primeira, Gestor na segunda). Cada organização é criada
/// uma única vez — a existência do CNPJ é a guarda — e usuários já cadastrados são reaproveitados, nunca alterados.
/// O administrador da plataforma não é criado aqui: ele continua vindo do <see cref="AdminPlataformaSeeder"/>.
/// </summary>
public static class DadosDeDemonstracaoSeeder
{
    /// <summary>Desliga o seeder (usado pelos testes de integração, que precisam de base determinística).</summary>
    public const string ChaveHabilitado = "Bootstrap:DadosDemonstracao";

    /// <summary>Senha das contas de demonstração; sem isso vale <see cref="SenhaPadrao"/>.</summary>
    public const string ChaveSenha = "Bootstrap:SenhaDemonstracao";

    public const string SenhaPadrao = "OrangeSenha@123";

    public const string EmailCamila = "camila.duarte@orange.com";
    public const string EmailBruno = "bruno.ferreira@orange.com";
    public const string CpfBruno = "529.982.247-25";

    public const string CnpjOrganizacaoUm = "11.444.777/0001-61";
    public const string CnpjOrganizacaoDois = "45.723.174/0001-10";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DadosDeDemonstracaoSeeder));

        if (!configuration.GetValue(ChaveHabilitado, true))
            return;

        var senha = configuration[ChaveSenha] is { Length: > 0 } configurada ? configurada : SenhaPadrao;

        // O hash de BCrypt é caro: só é calculado quando existe usuário novo para criar.
        var hash = new Lazy<string>(() => passwordHasher.Hash(senha));

        var criadas = new List<string>();

        if (await CriarOrganizacaoUmAsync(context, hash, logger, cancellationToken))
            criadas.Add("Orange Tecnologia");

        if (await CriarOrganizacaoDoisAsync(context, hash, logger, cancellationToken))
            criadas.Add("Nimbus Consultoria");

        if (criadas.Count == 0)
        {
            logger.LogInformation("Dados de demonstração já presentes; nada foi criado.");
            return;
        }

        logger.LogWarning(
            "Dados de demonstração criados ({Organizacoes}) com os acessos {EmailCamila} e {EmailBruno}. " +
            "Troque as senhas ou defina '{ChaveSenha}' em ambientes expostos.",
            string.Join(", ", criadas), EmailCamila, EmailBruno, ChaveSenha);
    }

    private static async Task<bool> CriarOrganizacaoUmAsync(
        AppDbContext context, Lazy<string> hash, ILogger logger, CancellationToken cancellationToken)
    {
        if (await JaExisteAsync(context, CnpjOrganizacaoUm, cancellationToken))
            return false;

        var organizacao = Organizacao.Create(
            CnpjOrganizacaoUm,
            EnderecoContato.Create(
                "Orange Tecnologia", "Orange Tecnologia Ltda", "Av. Paulista, 1000", "Bela Vista",
                "São Paulo", "01310-100", "SP", "contato@orange.com", "11 98765-4321"),
            percentualImposto: 10);

        var camila = await ObterOuCriarUsuarioAsync(context, hash, "Camila Duarte", EmailCamila, cpf: null, logger, cancellationToken);
        camila.RegistrarAcesso(organizacao.Id);
        var administradora = Parceiro.Create(
            organizacao.Id, "Camila Duarte", cpf: null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Administrativo,
            custoHora: 0, PerfilUsuario.Administrador, camila.Id);

        var bruno = await ObterOuCriarUsuarioAsync(context, hash, "Bruno Ferreira", EmailBruno, CpfBruno, logger, cancellationToken);
        bruno.RegistrarAcesso(organizacao.Id);
        var desenvolvedor = Parceiro.Create(
            organizacao.Id, "Bruno Ferreira", bruno.Cpf?.Value, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor,
            custoHora: 80, PerfilUsuario.Colaborador, bruno.Id);

        // Bruno é desenvolvedor aqui, e o projeto exige gerente responsável: uma gerente ainda sem acesso ao sistema.
        var gerente = Parceiro.Create(
            organizacao.Id, "Helena Martins", cpf: null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.GerenteDeProjetos,
            custoHora: 100, PerfilUsuario.Gestor);

        var conta = Conta.Create(
            organizacao.Id, "06.990.590/0001-23",
            EnderecoContato.Create(
                "Mercato Varejo", "Mercato Comércio Varejista S.A.", "Rua das Palmeiras, 320", "Centro",
                "Campinas", "13010-000", "SP", "financeiro@mercato.com.br", "19 3232-4545"));

        var tipoGerente = TipoGerente.Create(organizacao.Id, "Gerente de Projeto");
        var tipoDeProjeto = TipoDeProjeto.Create(
            organizacao.Id, "Projeto Fechado", "PF", controlaCustoEVenda: true, [(tipoGerente.Id, true)]);

        var projeto = Projeto.Create(
            organizacao.Id, conta.Id, "ORA-001", "Portal do Cliente",
            "Portal de autoatendimento para os clientes do varejo.", gerente.Id,
            tipoDeProjeto.Id, codigoProposta: null, controlaCustoEVenda: true, custoComercialPlanejado: 40000, valorVenda: 80000,
            percentualImpostoOrganizacao: organizacao.PercentualImposto);
        var projetoGerente = ProjetoGerente.Create(organizacao.Id, projeto.Id, tipoGerente.Id, gerente.Id);

        var planejamento = PlanejamentoProjeto.Create(organizacao.Id, projeto.Id, desenvolvedor.Id, 160, desenvolvedor.CustoHora);

        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var apontamentos = new[]
        {
            ApontamentoProjeto.Create(organizacao.Id, desenvolvedor.Id, hoje.AddDays(-3), projeto.Id, "Modelagem do catálogo de produtos.", 6, hoje),
            ApontamentoProjeto.Create(organizacao.Id, desenvolvedor.Id, hoje.AddDays(-2), projeto.Id, "API de pedidos.", 8, hoje),
            ApontamentoProjeto.Create(organizacao.Id, desenvolvedor.Id, hoje.AddDays(-1), projeto.Id, "Correções apontadas na revisão.", 4, hoje),
        };

        await context.Organizacoes.AddAsync(organizacao, cancellationToken);
        await context.Parceiros.AddRangeAsync([administradora, desenvolvedor, gerente], cancellationToken);
        await context.Contas.AddAsync(conta, cancellationToken);
        await context.TiposGerente.AddAsync(tipoGerente, cancellationToken);
        await context.TiposDeProjeto.AddAsync(tipoDeProjeto, cancellationToken);
        await context.Projetos.AddAsync(projeto, cancellationToken);
        await context.ProjetosGerentes.AddAsync(projetoGerente, cancellationToken);
        await context.PlanejamentosProjeto.AddAsync(planejamento, cancellationToken);
        await context.ApontamentosProjeto.AddRangeAsync(apontamentos, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static async Task<bool> CriarOrganizacaoDoisAsync(
        AppDbContext context, Lazy<string> hash, ILogger logger, CancellationToken cancellationToken)
    {
        if (await JaExisteAsync(context, CnpjOrganizacaoDois, cancellationToken))
            return false;

        var organizacao = Organizacao.Create(
            CnpjOrganizacaoDois,
            EnderecoContato.Create(
                "Nimbus Consultoria", "Nimbus Consultoria em TI Ltda", "Rua Sete de Setembro, 45", "Centro",
                "Florianópolis", "88010-000", "SC", "contato@nimbus.com.br", "48 3344-5566"),
            percentualImposto: 8);

        var camila = await ObterOuCriarUsuarioAsync(context, hash, "Camila Duarte", EmailCamila, cpf: null, logger, cancellationToken);
        camila.RegistrarAcesso(organizacao.Id);
        var administradora = Parceiro.Create(
            organizacao.Id, "Camila Duarte", cpf: null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Administrativo,
            custoHora: 0, PerfilUsuario.Administrador, camila.Id);

        // Na segunda organização Bruno é gestor: gerencia o projeto e também aponta horas nele.
        var bruno = await ObterOuCriarUsuarioAsync(context, hash, "Bruno Ferreira", EmailBruno, CpfBruno, logger, cancellationToken);
        var gestor = Parceiro.Create(
            organizacao.Id, "Bruno Ferreira", bruno.Cpf?.Value, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.GerenteDeProjetos,
            custoHora: 120, PerfilUsuario.Gestor, bruno.Id);

        var conta = Conta.Create(
            organizacao.Id, "30.611.698/0001-42",
            EnderecoContato.Create(
                "Clínica Aurora", "Clínica Aurora Saúde Ltda", "Av. Beira Mar, 780", "Agronômica",
                "Florianópolis", "88015-700", "SC", "contato@clinicaaurora.com.br", "48 3222-8899"));

        var tipoGerente = TipoGerente.Create(organizacao.Id, "Gerente de Projeto");
        var tipoDeProjeto = TipoDeProjeto.Create(
            organizacao.Id, "Time e Material", "TM", controlaCustoEVenda: true, [(tipoGerente.Id, true)]);

        var projeto = Projeto.Create(
            organizacao.Id, conta.Id, "NIM-001", "App de Agendamento",
            "Aplicativo de agendamento de consultas com integração ao prontuário.", gestor.Id,
            tipoDeProjeto.Id, codigoProposta: null, controlaCustoEVenda: true, custoComercialPlanejado: 20000, valorVenda: 45000,
            percentualImpostoOrganizacao: organizacao.PercentualImposto);
        var projetoGerente = ProjetoGerente.Create(organizacao.Id, projeto.Id, tipoGerente.Id, gestor.Id);

        var planejamento = PlanejamentoProjeto.Create(organizacao.Id, projeto.Id, gestor.Id, 80, gestor.CustoHora);

        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var apontamentos = new[]
        {
            ApontamentoProjeto.Create(organizacao.Id, gestor.Id, hoje.AddDays(-2), projeto.Id, "Levantamento com a equipe clínica.", 8, hoje),
            ApontamentoProjeto.Create(organizacao.Id, gestor.Id, hoje.AddDays(-1), projeto.Id, "Fluxo de agendamento no aplicativo.", 6, hoje),
        };

        await context.Organizacoes.AddAsync(organizacao, cancellationToken);
        await context.Parceiros.AddRangeAsync([administradora, gestor], cancellationToken);
        await context.Contas.AddAsync(conta, cancellationToken);
        await context.TiposGerente.AddAsync(tipoGerente, cancellationToken);
        await context.TiposDeProjeto.AddAsync(tipoDeProjeto, cancellationToken);
        await context.Projetos.AddAsync(projeto, cancellationToken);
        await context.ProjetosGerentes.AddAsync(projetoGerente, cancellationToken);
        await context.PlanejamentosProjeto.AddAsync(planejamento, cancellationToken);
        await context.ApontamentosProjeto.AddRangeAsync(apontamentos, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static async Task<bool> JaExisteAsync(AppDbContext context, string cnpj, CancellationToken cancellationToken)
    {
        var valor = Cnpj.Create(cnpj);
        return await context.Organizacoes.AnyAsync(o => o.Cnpj == valor, cancellationToken);
    }

    /// <summary>
    /// Reaproveita a conta já cadastrada com o mesmo e-mail (senha e nome ficam como estão) ou cria uma nova.
    /// </summary>
    private static async Task<Usuario> ObterOuCriarUsuarioAsync(
        AppDbContext context, Lazy<string> hash, string nome, string email, string? cpf, ILogger logger, CancellationToken cancellationToken)
    {
        var valorEmail = Email.Create(email);
        var existente = await context.Usuarios.FirstOrDefaultAsync(u => u.Email == valorEmail, cancellationToken);

        if (existente is not null)
            return existente;

        // O CPF é único entre todos os usuários: se já pertence a outra conta, a de demonstração nasce sem ele.
        if (cpf is not null)
        {
            var valorCpf = Cpf.Create(cpf);
            if (await context.Usuarios.AnyAsync(u => u.Cpf == valorCpf, cancellationToken))
            {
                logger.LogWarning("O CPF de {Nome} já pertence a outro usuário; a conta de demonstração foi criada sem CPF.", nome);
                cpf = null;
            }
        }

        var usuario = Usuario.Create(nome, email, hash.Value, cpf);
        await context.Usuarios.AddAsync(usuario, cancellationToken);

        return usuario;
    }
}
