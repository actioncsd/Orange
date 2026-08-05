using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ActionOrange.Infrastructure.Adapters.Startup;

/// <summary>
/// AdminGeral é um perfil cross-tenant que não pode ser criado pela API pública (nem pela tela de
/// usuários, nem pelo registro de organização) — mas antes desta seed não existia NENHUM jeito de
/// criar o primeiro AdminGeral do sistema. Roda uma única vez, de forma idempotente: se já existe
/// algum usuário AdminGeral, não faz nada.
/// </summary>
public static class AdminGeralSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminGeralSeeder");

        var jaExisteAdminGeral = await context.Usuarios.AnyAsync(u => u.Perfil == PerfilUsuario.AdminGeral, cancellationToken);
        if (jaExisteAdminGeral)
            return;

        var email = configuration["Bootstrap:AdminGeralEmail"] ?? "admingeral@actionorange.local";
        var senha = configuration["Bootstrap:AdminGeralSenha"] ?? "TrocarSenha@123";

        var organizacao = await context.Organizacoes.FirstOrDefaultAsync(cancellationToken);
        if (organizacao is null)
        {
            organizacao = Organizacao.Create(
                "11.444.777/0001-61", "Organização Raiz", "Organização Raiz (Sistema)",
                "N/A", "N/A", "N/A", "00000-000", "SP", email, "00000000000", 0);

            await context.Organizacoes.AddAsync(organizacao, cancellationToken);
        }

        var usuario = Usuario.Create(organizacao.Id, null, "Administrador Geral", email, passwordHasher.Hash(senha), PerfilUsuario.AdminGeral);
        await context.Usuarios.AddAsync(usuario, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            "AdminGeral inicial criado. Email: {Email} — troque a senha padrão imediatamente após o primeiro login.", email);
    }
}
