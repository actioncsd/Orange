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

    /// <summary>
    /// Cria o AdminGeral somente quando 'Bootstrap:AdminGeralEmail' e 'Bootstrap:AdminGeralSenha' estão configurados
    /// (sem credenciais padrão). Usuários de demonstração só são criados quando <paramref name="incluirUsuariosDemonstracao"/>
    /// é verdadeiro (ambiente de desenvolvimento), usando 'Bootstrap:SenhaUsuariosDemonstracao'.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services, bool incluirUsuariosDemonstracao, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminGeralSeeder");

        var jaExisteAdminGeral = await context.Usuarios.AnyAsync(u => u.Perfil == PerfilUsuario.AdminGeral, cancellationToken);
        if (jaExisteAdminGeral)
            return;

        var email = configuration["Bootstrap:AdminGeralEmail"];
        var senhaAdminGeral = configuration["Bootstrap:AdminGeralSenha"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senhaAdminGeral) || senhaAdminGeral.Length < TamanhoMinimoSenha)
        {
            logger.LogWarning(
                "Nenhum AdminGeral cadastrado. Defina 'Bootstrap:AdminGeralEmail' e 'Bootstrap:AdminGeralSenha' (mínimo {TamanhoMinimo} caracteres) para criá-lo na inicialização.",
                TamanhoMinimoSenha);
            return;
        }

        var organizacao = await context.Organizacoes.FirstOrDefaultAsync(cancellationToken);
        if (organizacao is null)
        {
            var dados = EnderecoContato.Create(
                "Organização Raiz", "Organização Raiz (Sistema)", "N/A", "N/A", "N/A",
                "00000-000", "SP", email, "00000000000");

            organizacao = Organizacao.Create("11.444.777/0001-61", dados, 0);

            await context.Organizacoes.AddAsync(organizacao, cancellationToken);
        }

        var adminGeral = Usuario.Create(
            organizacao.Id, null, "Administrador Geral", email, passwordHasher.Hash(senhaAdminGeral), PerfilUsuario.AdminGeral);
        await context.Usuarios.AddAsync(adminGeral, cancellationToken);

        var senhaDemonstracao = configuration["Bootstrap:SenhaUsuariosDemonstracao"];
        var criarDemonstracao = incluirUsuariosDemonstracao
            && !string.IsNullOrWhiteSpace(senhaDemonstracao) && senhaDemonstracao.Length >= TamanhoMinimoSenha;

        if (criarDemonstracao)
            await AdicionarUsuariosDemonstracaoAsync(context, passwordHasher, organizacao, senhaDemonstracao!, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            "AdminGeral criado: {AdminGeralEmail}. Usuários de demonstração: {Demonstracao}.",
            email, criarDemonstracao ? "camila.duarte@orange.com, bruno.ferreira@orange.com" : "não criados");
    }

    private static async Task AdicionarUsuariosDemonstracaoAsync(
        AppDbContext context, IPasswordHasher passwordHasher, Organizacao organizacao, string senha, CancellationToken cancellationToken)
    {
        var administrador = Usuario.Create(
            organizacao.Id, null, "Camila Duarte", "camila.duarte@orange.com", passwordHasher.Hash(senha), PerfilUsuario.Administrador);
        await context.Usuarios.AddAsync(administrador, cancellationToken);

        var parceiroColaborador = Parceiro.Create(
            organizacao.Id, "Bruno Ferreira", "529.982.247-25", TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 0);
        await context.Parceiros.AddAsync(parceiroColaborador, cancellationToken);

        var colaborador = Usuario.Create(
            organizacao.Id, parceiroColaborador.Id, "Bruno Ferreira", "bruno.ferreira@orange.com", passwordHasher.Hash(senha), PerfilUsuario.Colaborador);
        await context.Usuarios.AddAsync(colaborador, cancellationToken);
    }
}
