using FluentValidation;
using FrotaApi.Domain.DTOs;

namespace FrotaApi.Domain.Validators
{
    public class LoginDtoValidator : AbstractValidator<LoginDto>
    {
        public LoginDtoValidator()
        {
            RuleFor(dto => dto.Email)
                .NotEmpty().WithMessage("E-mail não pode ser vazio.")
                .EmailAddress().WithMessage("E-mail inválido.");
            RuleFor(dto => dto.Senha)
                .NotEmpty().WithMessage("Senha não pode ser vazia.");
        }
    }
}
