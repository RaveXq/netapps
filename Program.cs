using System.Text;
using FluentValidation;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Middleware;
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Security;
using IoTTelemetryLab.Services;
using IoTTelemetryLab.Settings;
using IoTTelemetryLab.Validation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ===== 1. Реєстрація служб =====

// 1.1 База даних
var csb = new SqliteConnectionStringBuilder(
    builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Не знайдено ConnectionStrings:Default в appsettings.json"));
csb.DataSource = Path.Combine(AppContext.BaseDirectory, csb.DataSource);

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseSqlite(csb.ConnectionString)
    .LogTo(SqlCommandCounter.OnLog,
           new[] { DbLoggerCategory.Database.Command.Name },
           LogLevel.Information));

// 1.2 Репозиторії та налаштування
builder.Services.AddScoped<ITelemetryRepository, TelemetryRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.Configure<TelemetrySettings>(builder.Configuration.GetSection("Telemetry"));
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

// 1.3 Контролери, валідація, єдиний формат помилок
builder.Services.AddControllers();
builder.Services.AddValidatorsFromAssemblyContaining<CreateReadingRequestValidator>();
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// 1.4 Безпека
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("Не знайдено секцію Jwt в appsettings.json");

if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
{
    throw new InvalidOperationException("Jwt:Key має містити щонайменше 32 байти (256 біт) для HS256.");
}

builder.Services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddSingleton<ITokenService, TokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;   // імена claims лишаються як у токені
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.CanWriteReadings, policy =>
        policy.RequireAssertion(context =>
            context.User.IsInRole(Roles.Admin) ||
            context.User.HasClaim(c => c.Type == "source")));
});

var app = builder.Build();

// ===== 2. Підготовка бази =====
await DbInitializer.InitializeAsync(app.Services);

// ===== 3. Конвеєр Middleware: порядок має значення =====
app.UseMiddleware<RequestTimingMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();   // хто звертається?
app.UseAuthorization();    // що йому дозволено?

app.MapControllers();

app.Run();
