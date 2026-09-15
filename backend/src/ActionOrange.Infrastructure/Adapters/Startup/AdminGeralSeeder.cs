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

public static class AdminGeralSeeder
{
    private const int TamanhoMinimoSenha = 8;
    private const string CnpjOrganizacaoDemonstracao = "11.444.777/0001-61";

    /// <summary>
    /// Cria o administrador da plataforma somente quando 'Bootstrap:AdminGeralEmail' e 'Bootstrap:AdminGeralSenha' estão
    /// configurados (sem credenciais padrão). Quando <paramref name="incluirUsuariosDemonstracao"/> é verdadeiro (ambiente de
    /// desenvolvimento) e 'Bootstrap:SenhaUsuariosDemonstracao' está definida, cria também uma organização de demonstração.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services, bool incluirUsuariosDemonstracao, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminGeralSeeder");

        await CriarAdminPlataformaAsync(context, passwordHasher, configuration, logger, cancellationToken);

        var senhaDemonstracao = configuration["Bootstrap:SenhaUsuariosDemonstracao"];
        if (incluirUsuariosDemonstracao && !string.IsNullOrWhiteSpace(senhaDemonstracao) && senhaDemonstracao.Length >= TamanhoMinimoSenha)
            await CriarOrganizacaoDemonstracaoAsync(context, passwordHasher, senhaDemonstracao, logger, cancellationToken);
    }

    private static async Task CriarAdminPlataformaAsync(
        AppDbContext context, IPasswordHasher passwordHasher, IConfiguration configuration, ILogger logger, CancellationToken cancellationToken)
    {
        if (await context.Usuarios.AnyAsync(u => u.EhAdminPlataforma, cancellationToken))
            return;

        var email = configuration["Bootstrap:AdminGeralEmail"];
        var senha = configuration["Bootstrap:AdminGeralSenha"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha) || senha.Length < TamanhoMinimoSenha)
        {
            logger.LogWarning(
                "Nenhum administrador da plataforma cadastrado. Defina 'Bootstrap:AdminGeralEmail' e 'Bootstrap:AdminGeralSenha' (mínimo {TamanhoMinimo} caracteres) para criá-lo na inicialização.",
                TamanhoMinimoSenha);
            return;
        }

        await context.Usuarios.AddAsync(Usuario.CriarAdminPlataforma("Administrador Geral", email, passwordHasher.Hash(senha)), cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        logger.LogWarning("Administrador da plataforma criado: {AdminGeralEmail}.", email);
    }

    private static async Task CriarOrganizacaoDemonstracaoAsync(
        AppDbContext context, IPasswordHasher passwordHasher, string senha, ILogger logger, CancellationToken cancellationToken)
    {
        var cnpj = Cnpj.Create(CnpjOrganizacaoDemonstracao);
        if (await context.Organizacoes.AnyAsync(o => o.Cnpj == cnpj, cancellationToken))
            return;

        var dados = EnderecoContato.Create(
            "Organização Demonstração", "Organização Demonstração Ltda", "N/A", "N/A", "N/A",
            "00000-000", "SP", "demonstracao@orange.com", "00000000000");
        var organizacao = Organizacao.Create(CnpjOrganizacaoDemonstracao, dados, 0);

        var camila = Usuario.Create("Camila Duarte", "camila.duarte@orange.com", passwordHasher.Hash(senha));
        camila.RegistrarAcesso(organizacao.Id);
        var administradora = Parceiro.Create(
            organizacao.Id, "Camila Duarte", cpf: null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Administrativo, 0,
            PerfilUsuario.Administrador, camila.Id);

        var bruno = Usuario.Create("Bruno Ferreira", "bruno.ferreira@orange.com", passwordHasher.Hash(senha), "529.982.247-25");
        bruno.RegistrarAcesso(organizacao.Id);
        var colaborador = Parceiro.Create(
            organizacao.Id, "Bruno Ferreira", "529.982.247-25", TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 0,
            PerfilUsuario.Colaborador, bruno.Id);

        await context.Organizacoes.AddAsync(organizacao, cancellationToken);
        await context.Usuarios.AddRangeAsync([camila, bruno], cancellationToken);
        await context.Parceiros.AddRangeAsync([administradora, colaborador], cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        logger.LogWarning("Organização de demonstração criada com camila.duarte@orange.com (Administrador) e bruno.ferreira@orange.com (Colaborador).");
    }
}
