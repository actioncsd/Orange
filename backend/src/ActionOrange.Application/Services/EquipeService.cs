using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Services;

/// <summary>
/// Gestão dos membros da organização ativa. Mudar o perfil ou inativar alguém derruba a sessão dessa pessoa nesta
/// organização (a validação da sessão compara o vínculo), sem afetar as demais organizações dela.
/// </summary>
public class EquipeService(
    IParceiroRepository parceiroRepository,
    IProjetoRepository projetoRepository,
    IUsuarioRepository usuarioRepository,
    ISessaoAutenticada sessao,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext) : IEquipeService
{
    public async Task<IReadOnlyList<MembroEquipeDto>> ListarAsync(BuscaAtivoQuery query, CancellationToken cancellationToken = default)
    {
        var membros = await parceiroRepository.ListarMembrosAsync(new FiltroParceiro(query.Busca, query.Ativo), cancellationToken);
        return membros.Select(MontarDto).ToList();
    }

    public async Task<MembroEquipeDto> AtualizarAsync(Guid id, AtualizarMembroCommand comando, CancellationToken cancellationToken = default)
    {
        var membro = await ObterMembroAsync(id, cancellationToken);
        var perfilAnterior = membro.Perfil;

        if (comando.Perfil != PerfilUsuario.Administrador)
            await GarantirQueNaoEhOUltimoAdministradorAsync(membro, cancellationToken);

        if (membro.EhGerente && comando.Funcao != FuncaoParceiro.GerenteDeProjetos
            && await projetoRepository.ExisteAtivoComGerenteAsync(membro.Id, cancellationToken))
            throw new DomainException(
                "Esta pessoa é gerente responsável de projetos ativos. Troque o gerente desses projetos antes de mudar a função.");

        membro.AtualizarCondicoes(comando.Perfil, comando.Funcao, comando.TipoContrato, comando.CustoHora);

        await parceiroRepository.UpdateAsync(membro, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        // Quem muda o próprio perfil continua logado, já com as permissões novas.
        if (membro.Perfil != perfilAnterior && EhOProprioUsuario(membro))
            await ReabrirSessaoAsync(membro, cancellationToken);

        return await ObterDtoAsync(membro.Id, cancellationToken);
    }

    public async Task<MembroEquipeDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var membro = await ObterMembroAsync(id, cancellationToken);

        membro.Ativar();
        await parceiroRepository.UpdateAsync(membro, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await ObterDtoAsync(membro.Id, cancellationToken);
    }

    public async Task<MembroEquipeDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var membro = await ObterMembroAsync(id, cancellationToken);

        if (EhOProprioUsuario(membro))
            throw new DomainException("Você não pode inativar o seu próprio acesso.");

        await GarantirQueNaoEhOUltimoAdministradorAsync(membro, cancellationToken);

        // Mesma regra da troca de função: gerente de projeto ativo não sai sem que o projeto receba outro gerente.
        if (await projetoRepository.ExisteAtivoComGerenteAsync(membro.Id, cancellationToken))
            throw new DomainException(
                "Esta pessoa é gerente de projetos ativos. Troque o gerente desses projetos antes de inativá-la.");

        membro.Inativar();
        await parceiroRepository.UpdateAsync(membro, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await ObterDtoAsync(membro.Id, cancellationToken);
    }

    private async Task GarantirQueNaoEhOUltimoAdministradorAsync(Parceiro membro, CancellationToken cancellationToken)
    {
        if (!membro.EhAdministradorAtivo)
            return;

        if (await parceiroRepository.ContarAdministradoresAtivosAsync(cancellationToken) <= 1)
            throw new DomainException(
                "A organização precisa de pelo menos um Administrador ativo. Defina outro Administrador antes de alterar este acesso.");
    }

    private async Task ReabrirSessaoAsync(Parceiro membro, CancellationToken cancellationToken)
    {
        var usuario = await usuarioRepository.GetByIdAsync(membro.UsuarioId!.Value, cancellationToken)
            ?? throw new DomainException("Sessão não encontrada.");

        await sessao.EntrarAsync(usuario, membro, cancellationToken);
    }

    private bool EhOProprioUsuario(Parceiro membro) => membro.UsuarioId is not null && membro.UsuarioId == tenantContext.UsuarioId;

    private async Task<Parceiro> ObterMembroAsync(Guid id, CancellationToken cancellationToken)
    {
        var membro = await parceiroRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Membro não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(membro.OrganizacaoId);

        return membro;
    }

    private async Task<MembroEquipeDto> ObterDtoAsync(Guid id, CancellationToken cancellationToken)
        => MontarDto(await parceiroRepository.GetMembroAsync(id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Membro não encontrado."));

    private static MembroEquipeDto MontarDto(MembroDaOrganizacao m) => new(
        m.Id, m.UsuarioId, m.Nome, m.Email, m.Cpf, m.Perfil.ToString(), m.Funcao.ToString(), m.TipoContrato.ToString(),
        m.CustoHora, m.Ativo, m.DataEntrada, m.UsuarioId is not null);
}
