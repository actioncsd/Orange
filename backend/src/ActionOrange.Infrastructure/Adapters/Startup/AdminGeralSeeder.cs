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

        var email = configuration["Bootstrap:AdminGeralEmail"] ?? "rafael.nogueira@orange.com";
        var senhaAdminGeral = configuration["Bootstrap:AdminGeralSenha"] ?? "OrangeSenha@123";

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
            organizacao.Id, null, "Rafael Nogueira", email, passwordHasher.Hash(senhaAdminGeral), PerfilUsuario.AdminGeral);
        await context.Usuarios.AddAsync(adminGeral, cancellationToken);

        var administrador = Usuario.Create(
            organizacao.Id, null, "Camila Duarte", "camila.duarte@orange.com", passwordHasher.Hash("OrangeSenha@123"), PerfilUsuario.Administrador);
        await context.Usuarios.AddAsync(administrador, cancellationToken);

        var parceiroColaborador = Parceiro.Create(
            organizacao.Id, "Bruno Ferreira", "529.982.247-25", TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 0);
        await context.Parceiros.AddAsync(parceiroColaborador, cancellationToken);

        var colaborador = Usuario.Create(
            organizacao.Id, parceiroColaborador.Id, "Bruno Ferreira", "bruno.ferreira@orange.com", passwordHasher.Hash("OrangeSenha@123"), PerfilUsuario.Colaborador);
        await context.Usuarios.AddAsync(colaborador, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            "Usuários iniciais criados. AdminGeral: {AdminGeralEmail} | Administrador: camila.duarte@orange.com | Colaborador: bruno.ferreira@orange.com — troque as senhas padrão imediatamente após o primeiro login.",
            email);
    }
}
