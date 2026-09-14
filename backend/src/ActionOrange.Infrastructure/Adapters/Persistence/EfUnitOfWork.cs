using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;

namespace ActionOrange.Infrastructure.Adapters.Persistence;

public class EfUnitOfWork(AppDbContext context) : IUnitOfWork
{
    // SaveChanges envolve todas as alterações pendentes em uma única transação.
    public async Task SalvarAsync(CancellationToken cancellationToken = default)
        => await context.SaveChangesAsync(cancellationToken);
}
