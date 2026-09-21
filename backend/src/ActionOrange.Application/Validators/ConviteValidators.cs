using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class EnviarConviteCommandValidator : AbstractValidator<EnviarConviteCommand>
{
    public EnviarConviteCommandValidator()
    {
        RuleFor(x => x.Email).Email();
        RuleFor(x => x.Perfil).IsInEnum().WithMessage("Perfil inválido.");
        RuleFor(x => x.Funcao).IsInEnum().WithMessage("Função inválida.");
        RuleFor(x => x.TipoContrato).IsInEnum().WithMessage("Tipo de contrato inválido.");
        RuleFor(x => x.CustoHora).GreaterThanOrEqualTo(0).WithMessage("Custo hora não pode ser negativo.");

        When(x => x.ProjetoId is not null, () =>
        {
            RuleFor(x => x.ProjetoId).NotEqual(Guid.Empty).WithMessage("Projeto inválido.");
            RuleFor(x => x.HorasPlanejadas).NotNull().GreaterThan(0).WithMessage("Informe as horas planejadas no projeto.");
            RuleFor(x => x.CustoHoraEspecifico).GreaterThanOrEqualTo(0).When(x => x.CustoHoraEspecifico is not null)
                .WithMessage("Custo hora específico não pode ser negativo.");
        });
    }
}

public class AceitarConviteComNovaContaCommandValidator : AbstractValidator<AceitarConviteComNovaContaCommand>
{
    public AceitarConviteComNovaContaCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Cpf).Cpf();
        RuleFor(x => x.Senha).Senha();
        RuleFor(x => x.ConfirmarSenha).NotEmpty().WithMessage("Confirmação de senha é obrigatória.")
            .Equal(x => x.Senha).WithMessage("As senhas informadas não coincidem.");
    }
}

public class AceitarConviteComContaExistenteCommandValidator : AbstractValidator<AceitarConviteComContaExistenteCommand>
{
    public AceitarConviteComContaExistenteCommandValidator()
    {
        RuleFor(x => x.Senha).NotEmpty().WithMessage("Senha é obrigatória.");
    }
}
