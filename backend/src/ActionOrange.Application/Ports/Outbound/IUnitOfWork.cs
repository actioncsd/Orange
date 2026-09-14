namespace ActionOrange.Application.Ports.Outbound;

public interface IUnitOfWork
{
    Task<T> ExecutarEmTransacaoAsync<T>(Func<Task<T>> operacao, CancellationToken cancellationToken = default);
}
