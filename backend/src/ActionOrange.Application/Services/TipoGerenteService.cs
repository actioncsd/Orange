using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Services;

public class TipoGerenteService(
    ITipoGerenteRepository repository,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext) : ITipoGerenteService
{
    public async Task<IReadOnlyList<TipoGerenteDto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default)
        => (await repository.ListarAsync(ativo, cancellationToken)).Select(MontarDto).ToList();

    public async Task<TipoGerenteDto> CreateAsync(CriarTipoGerenteCommand comando, CancellationToken cancellationToken = default)
    {
        var tipo = TipoGerente.Create(tenantContext.OrganizacaoId, comando.Nome);
        await GarantirNomeDisponivelAsync(tipo.Nome, null, cancellationToken);

        await repository.AddAsync(tipo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return MontarDto(tipo);
    }

    public async Task<TipoGerenteDto> UpdateAsync(Guid id, AtualizarTipoGerenteCommand comando, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterAsync(id, cancellationToken);

        tipo.Renomear(comando.Nome);
        await GarantirNomeDisponivelAsync(tipo.Nome, tipo.Id, cancellationToken);

        await repository.UpdateAsync(tipo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return MontarDto(tipo);
    }

    public async Task<TipoGerenteDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterAsync(id, cancellationToken);

        tipo.Ativar();
        await repository.UpdateAsync(tipo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return MontarDto(tipo);
    }

    public async Task<TipoGerenteDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterAsync(id, cancellationToken);

        tipo.Inativar();
        await repository.UpdateAsync(tipo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return MontarDto(tipo);
    }

    public async Task ExcluirAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterAsync(id, cancellationToken);

        if (await repository.EmUsoAsync(tipo.Id, cancellationToken))
            throw new DomainException("Este tipo de gerente está em uso e não pode ser excluído. Inative-o.");

        await repository.RemoveAsync(tipo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);
    }

    private async Task<TipoGerente> ObterAsync(Guid id, CancellationToken cancellationToken)
    {
        var tipo = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Tipo de gerente não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(tipo.OrganizacaoId);

        return tipo;
    }

    private async Task GarantirNomeDisponivelAsync(string nome, Guid? ignorarId, CancellationToken cancellationToken)
    {
        if (await repository.ExisteComNomeAsync(nome, ignorarId, cancellationToken))
            throw new CampoInvalidoException("Nome", "Já existe um tipo de gerente com este nome.");
    }

    private static TipoGerenteDto MontarDto(TipoGerente tipo) => new(tipo.Id, tipo.Nome, tipo.Ativo);
}
