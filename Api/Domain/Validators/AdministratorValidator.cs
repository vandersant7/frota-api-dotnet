using AutoTrackMinimalApi.Domain.Entity;
using FluentValidation;

namespace AutoTrackMinimalApi.Domain.Validators
{
    public class AdministratorValidator : AbstractValidator<Administrator>
    {
        public AdministratorValidator()
        {
            RuleFor(admin => admin.Email)
                .NotEmpty().WithMessage("E-mail não pode ser vazio")
                .EmailAddress().WithMessage("E-mail inválido")
                .MaximumLength(255).WithMessage("Tamanho de caracteres excedido");

            // A entidade guarda somente o hash; o tamanho da senha em texto puro
            // é validado na entrada (DTO/serviço), não aqui.
            RuleFor(admin => admin.PasswordHash)
                .NotEmpty().WithMessage("Hash de senha não pode ser vazio");

            RuleFor(admin => admin.Profile)
                .IsInEnum().WithMessage("Perfil inválido");
        }
    }
}
