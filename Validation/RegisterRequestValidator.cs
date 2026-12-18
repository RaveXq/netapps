// Validation/RegisterRequestValidator.cs
using FluentValidation;
using IoTTelemetryLab.Contracts;

namespace IoTTelemetryLab.Validation;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.UserName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Ім'я користувача обов'язкове.")
            .Length(3, 50).WithMessage("Ім'я користувача має містити від 3 до 50 символів.")
            .Matches("^[a-zA-Z0-9_.-]+$").WithMessage("Дозволені лише латинські літери, цифри та символи _ . -");

        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Пароль обов'язковий.")
            .MinimumLength(8).WithMessage("Пароль має містити щонайменше 8 символів.")
            .Matches("[A-Za-z]").WithMessage("Пароль має містити хоча б одну літеру.")
            .Matches("[0-9]").WithMessage("Пароль має містити хоча б одну цифру.");

        // Міжпольове правило: залежить від значення іншого поля
        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Підтвердження пароля не збігається з паролем.");
    }
}
