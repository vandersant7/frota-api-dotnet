using FluentValidation;
using FrotaApi.Domain.DTOs;

namespace FrotaApi.Domain.Validators
{
    public class VehicleDtoValidator : AbstractValidator<VehicleDTO>
    {
        public VehicleDtoValidator()
        {
            RuleFor(dto => dto.Nome)
                .NotEmpty().WithMessage("Nome não pode ser vazio.")
                .MaximumLength(150).WithMessage("Nome deve ter no máximo 150 caracteres.");
            RuleFor(dto => dto.Modelo)
                .NotEmpty().WithMessage("Modelo não pode ser vazio.")
                .MaximumLength(50).WithMessage("Modelo deve ter no máximo 50 caracteres.");
            RuleFor(dto => dto.AnoFabricacao)
                .InclusiveBetween(1950, DateTime.UtcNow.Year + 1)
                .WithMessage("Ano de fabricação deve estar entre 1950 e o ano seguinte ao atual.");
            RuleFor(dto => dto.Placa)
                .NotEmpty().WithMessage("Placa não pode ser vazia.")
                .Must(Placa.EhValida)
                .WithMessage("Placa inválida: use o formato antigo (ABC1234) ou Mercosul (ABC1D23).");
        }
    }
}
