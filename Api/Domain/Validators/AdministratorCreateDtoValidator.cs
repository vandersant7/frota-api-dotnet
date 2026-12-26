using FluentValidation;
using FrotaApi.Domain.DTOs;

namespace FrotaApi.Domain.Validators
{
    public class AdministratorCreateDtoValidator : AbstractValidator<AdministratorCreateDTO>
    {
        public AdministratorCreateDtoValidator()
        {
            RuleFor(dto => dto.Email)
                .NotEmpty().WithMessage("E-mail não pode ser vazio.")
                .EmailAddress().WithMessage("E-mail inválido.")
                .MaximumLength(255).WithMessage("E-mail deve ter no máximo 255 caracteres.");
            RuleFor(dto => dto.Password)
                .NotEmpty().WithMessage("Senha não pode ser vazia.")
                .MinimumLength(8).WithMessage("Senha deve ter no mínimo 8 caracteres.")
                .MaximumLength(100).WithMessage("Senha deve ter no máximo 100 caracteres.");
            RuleFor(dto => dto.Profile)
                .NotNull().WithMessage("Perfil não pode ser vazio.")
                .IsInEnum().WithMessage("Perfil inválido.");
        }
    }
}
