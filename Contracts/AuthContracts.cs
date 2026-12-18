// Contracts/AuthContracts.cs
using System.ComponentModel.DataAnnotations;

namespace IoTTelemetryLab.Contracts;

public record LoginRequest(
    [Required(ErrorMessage = "Ім'я користувача обов'язкове.")] string UserName,
    [Required(ErrorMessage = "Пароль обов'язковий.")] string Password);

public record LoginResponse(string Token, DateTime ExpiresAtUtc, string UserName, string Role);

// Поля nullable: їх перевіряє FluentValidation (див. RegisterRequestValidator)
public record RegisterRequest(string? UserName, string? Password, string? ConfirmPassword);

public record UserResponse(int Id, string UserName, string Role);
