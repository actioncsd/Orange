using ActionOrange.Application.Commands;
using ActionOrange.Domain.Enums;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class CriarUsuarioCommandValidator : AbstractValidator<CriarUsuarioCommand>
{
    public CriarUsuarioCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Email).Email();
        RuleFor(x => x.Senha).Senha();
        RuleFor(x => x.Perfil).IsInEnum();

        RuleFor(x => x.ParceiroId)
            .NotNull()
            .When(x => x.Perfil is PerfilUsuario.Gestor or PerfilUsuario.Colaborador)
            .WithMessage("Usuários com perfil Gestor ou Colaborador devem estar vinculados a um Parceiro.");
    }
}

public class AtualizarUsuarioCommandValidator : AbstractValidator<AtualizarUsuarioCommand>
{
    public AtualizarUsuarioCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Perfil).IsInEnum();

        RuleFor(x => x.ParceiroId)
            .NotNull()
            .When(x => x.Perfil is PerfilUsuario.Gestor or PerfilUsuario.Colaborador)
            .WithMessage("Usuários com perfil Gestor ou Colaborador devem estar vinculados a um Parceiro.");
    }
}
