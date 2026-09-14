using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence;

public class EfUnitOfWork(AppDbContext context) : IUnitOfWork
{
    public async Task<T> ExecutarEmTransacaoAsync<T>(Func<Task<T>> operacao, CancellationToken cancellationToken = default)
    {
        // Provedores não relacionais (ex.: InMemory nos testes) não suportam transações.
        if (!context.Database.IsRelational())
            return await operacao();

        var estrategia = context.Database.CreateExecutionStrategy();

        return await estrategia.ExecuteAsync(async () =>
        {
            await using var transacao = await context.Database.BeginTransactionAsync(cancellationToken);
            var resultado = await operacao();
            await transacao.CommitAsync(cancellationToken);
            return resultado;
        });
    }
}
