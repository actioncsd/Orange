namespace ActionOrange.Application.Ports.Outbound;

/// <summary>
/// Os repositórios apenas registram inclusões e alterações; o caso de uso grava tudo de uma vez
/// (uma única operação atômica) ao chamar <see cref="SalvarAsync"/>.
/// </summary>
public interface IUnitOfWork
{
    Task SalvarAsync(CancellationToken cancellationToken = default);
}
