// Validation/CreateReadingRequestValidator.cs
using FluentValidation;
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Settings;
using Microsoft.Extensions.Options;

namespace IoTTelemetryLab.Validation;

public class CreateReadingRequestValidator : AbstractValidator<CreateReadingRequest>
{
    private static readonly string[] AllowedSources = { "вентилятор", "двигун", "фон" };

    public CreateReadingRequestValidator(IOptions<TelemetrySettings> options)
    {
        var limits = options.Value;

        // Cascade(CascadeMode.Stop): якщо перше правило не виконано, наступні не перевіряються,
        // і клієнт отримує одне повідомлення, а не кілька після усіх перевірок
        RuleFor(x => x.Value)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Значення показу обов'язкове.")
            .InclusiveBetween(limits.MinValue, limits.MaxValue)
                .WithMessage("Значення показу має бути від {From} до {To}.");

        RuleFor(x => x.Timestamp)
            .Must(ts => ts <= DateTime.UtcNow.AddMinutes(1))   // запас у хвилину на розбіжність годинників
            .When(x => x.Timestamp.HasValue)
            .WithMessage("Час показу не може бути в майбутньому.");

        RuleFor(x => x.Source)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Джерело шуму обов'язкове.")
            .Must(s => s is not null && AllowedSources.Contains(s))
                .WithMessage("Джерело шуму має бути одним із значень: вентилятор, двигун, фон.");
    }
}
