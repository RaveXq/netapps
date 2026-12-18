// Validation/ValidationExtensions.cs
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace IoTTelemetryLab.Validation;

public static class ValidationExtensions
{
    // Переносить помилки FluentValidation у ModelState, щоб ValidationProblem(...)
    // сформував стандартну відповідь 400
    public static void AddTo(this ValidationResult result, ModelStateDictionary modelState)
    {
        foreach (var error in result.Errors)
        {
            modelState.AddModelError(error.PropertyName, error.ErrorMessage);
        }
    }
}
