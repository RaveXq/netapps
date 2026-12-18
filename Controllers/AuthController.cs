// Controllers/AuthController.cs
using FluentValidation;
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Security;
using IoTTelemetryLab.Services;
using IoTTelemetryLab.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]   // ці ендпоінти відкриті за визначенням: до входу токена ще немає
public class AuthController : ControllerBase
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher<AppUser> _hasher;
    private readonly ITokenService _tokens;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IUserRepository users,
        IPasswordHasher<AppUser> hasher,
        ITokenService tokens,
        IValidator<RegisterRequest> registerValidator,
        ILogger<AuthController> logger)
    {
        _users = users;
        _hasher = hasher;
        _tokens = tokens;
        _registerValidator = registerValidator;
        _logger = logger;
    }

    // POST api/auth/login      тіло: { "userName": "admin", "password": "..." }
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var userName = request.UserName.Trim().ToLowerInvariant();
        var user = await _users.FindByUserNameAsync(userName, ct);

        // Однакова відповідь, чи користувача немає, чи пароль хибний
        if (user is null ||
            _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Невдала спроба входу для {UserName}", userName);
            return Problem(
                title: "Помилка автентифікації",
                detail: "Невірне ім'я користувача або пароль.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var token = _tokens.CreateToken(user);
        _logger.LogInformation("Користувач {UserName} увійшов у систему", user.UserName);

        return new LoginResponse(token.Value, token.ExpiresAtUtc, user.UserName, user.Role);
    }

    // POST api/auth/register   тіло: { "userName": "...", "password": "...", "confirmPassword": "..." }
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var validation = await _registerValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            validation.AddTo(ModelState);
            return ValidationProblem(ModelState);
        }

        // Знак ! виправданий: валідатор гарантує, що значення непорожні
        var userName = request.UserName!.Trim().ToLowerInvariant();

        if (await _users.UserNameExistsAsync(userName, ct))
        {
            return Problem(
                title: "Конфлікт даних",
                detail: $"Користувач '{userName}' уже існує.",
                statusCode: StatusCodes.Status409Conflict);
        }

        // Роль задається лише тут і ніколи не береться із запиту
        var user = new AppUser { UserName = userName, Role = Roles.User };
        user.PasswordHash = _hasher.HashPassword(user, request.Password!);
        await _users.AddAsync(user, ct);

        _logger.LogInformation("Зареєстровано користувача {UserName}", user.UserName);
        return StatusCode(StatusCodes.Status201Created, new UserResponse(user.Id, user.UserName, user.Role));
    }
}
