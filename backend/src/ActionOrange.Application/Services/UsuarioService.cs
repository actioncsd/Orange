using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using AutoMapper;

namespace ActionOrange.Application.Services;

/// <summary>
/// Acessos da organização: cada "usuário" listado é a identidade global junto do seu vínculo (membro) com a
/// organização autenticada. Perfil e status são do vínculo; nome e e-mail são da identidade.
/// </summary>
public class UsuarioService(
    IUsuarioRepository usuarioRepository,
    IOrganizacaoRepository organizacaoRepository,
    IParceiroRepository parceiroRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IMapper mapper) : IUsuarioService
{
    public async Task<UsuarioDto> CreateAsync(CriarUsuarioCommand comando, CancellationToken cancellationToken = default)
    {
        var organizacao = await organizacaoRepository.GetByIdAsync(tenantContext.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        if (string.IsNullOrWhiteSpace(comando.Senha) || comando.Senha.Length < 8)
            throw new DomainException("A senha deve ter no mínimo 8 caracteres.");

        var emailNormalizado = Email.Create(comando.Email).Value;

        if (await usuarioRepository.GetByEmailAsync(emailNormalizado, cancellationToken) is not null)
            throw new DomainException("Já existe um usuário cadastrado com este email.");

        var usuario = Usuario.Create(comando.Nome, emailNormalizado, passwordHasher.Hash(comando.Senha));
        Parceiro membro;

        if (comando.ParceiroId is not null)
        {
            membro = await parceiroRepository.GetByIdAsync(comando.ParceiroId.Value, cancellationToken)
                ?? throw new DomainException("Parceiro não encontrado.");

            if (membro.UsuarioId is not null)
                throw new DomainException("Este parceiro já possui um acesso.");

            membro.VincularUsuario(usuario.Id);
            membro.DefinirPerfil(comando.Perfil);

            if (membro.Cpf is not null && !await usuarioRepository.ExisteComCpfAsync(membro.Cpf.Value, cancellationToken))
                usuario.DefinirCpf(membro.Cpf.Value);

            await parceiroRepository.UpdateAsync(membro, cancellationToken);
        }
        else
        {
            // Acesso sem parceiro prévio (ex.: administrador): o vínculo nasce com função administrativa.
            membro = Parceiro.Create(
                organizacao.Id, NomeDoMembro(comando.Nome), cpf: null, TipoContratoParceiro.CltPj8Horas,
                FuncaoParceiro.Administrativo, custoHora: 0m, comando.Perfil, usuario.Id);

            await parceiroRepository.AddAsync(membro, cancellationToken);
        }

        usuario.RegistrarAcesso(organizacao.Id);

        await usuarioRepository.AddAsync(usuario, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return UsuarioDto.De(usuario, membro);
    }

    public async Task<UsuarioDto> UpdateAsync(Guid id, AtualizarUsuarioCommand comando, CancellationToken cancellationToken = default)
    {
        var (usuario, membro) = await ObterUsuarioDoTenantAsync(id, cancellationToken);

        if (comando.ParceiroId is not null && comando.ParceiroId != membro.Id)
            throw new DomainException("Não é possível trocar o parceiro vinculado a um acesso existente.");

        // Mudar o perfil derruba só a sessão aberta nesta organização: a validação da sessão compara o perfil do vínculo.
        membro.DefinirPerfil(comando.Perfil);
        usuario.AtualizarNome(comando.Nome);

        await parceiroRepository.UpdateAsync(membro, cancellationToken);
        await usuarioRepository.UpdateAsync(usuario, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return UsuarioDto.De(usuario, membro);
    }

    public async Task<UsuarioDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (usuario, membro) = await ObterUsuarioDoTenantAsync(id, cancellationToken);

        membro.Ativar();
        await parceiroRepository.UpdateAsync(membro, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return UsuarioDto.De(usuario, membro);
    }

    public async Task<UsuarioDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (usuario, membro) = await ObterUsuarioDoTenantAsync(id, cancellationToken);

        // Inativa apenas o acesso a esta organização: a sessão aberta nela cai na próxima validação, mas a identidade
        // (e as sessões em outras organizações) continua válida — um tenant não derruba o usuário dos demais.
        membro.Inativar();

        await parceiroRepository.UpdateAsync(membro, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return UsuarioDto.De(usuario, membro);
    }

    public async Task<IReadOnlyList<UsuarioDto>> SearchAsync(BuscaAtivoQuery query, CancellationToken cancellationToken = default)
    {
        var filtro = mapper.Map<FiltroUsuario>(query) with { OrganizacaoId = tenantContext.OrganizacaoId };
        var membros = await usuarioRepository.SearchMembrosAsync(filtro, cancellationToken);
        return membros.Select(m => UsuarioDto.De(m.Usuario, m.Membro)).ToList();
    }

    private async Task<(Usuario Usuario, Parceiro Membro)> ObterUsuarioDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var membro = await parceiroRepository.GetByUsuarioIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Usuário com id '{id}' não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(membro.OrganizacaoId);

        var usuario = await usuarioRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Usuário com id '{id}' não encontrado.");

        return (usuario, membro);
    }

    // O nome do parceiro tem limite menor que o do usuário.
    private static string NomeDoMembro(string nome) => nome.Length <= 40 ? nome : nome[..40];
}
