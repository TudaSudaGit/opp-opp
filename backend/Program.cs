using System.Text;
using System.Threading.RateLimiting;
using System.Security.Claims;
using bugtracker.Data;
using bugtracker.Entities;
using bugtracker.Security;
using bugtracker.Services;
using bugtracker.Settings;
using bugtracker.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

if (jwtOptions.Key.Length < 32)
{
    throw new InvalidOperationException("Настройка Jwt:Key не задана или короче 32 символов.");
}

var emailOptions = builder.Configuration.GetSection(EmailOptions.SectionName).Get<EmailOptions>() ?? new EmailOptions();

var useSmtp = emailOptions.Provider.Equals("Smtp", StringComparison.OrdinalIgnoreCase);

if (useSmtp && (string.IsNullOrWhiteSpace(emailOptions.Host)
    || string.IsNullOrWhiteSpace(emailOptions.UserName)
    || string.IsNullOrWhiteSpace(emailOptions.Password)
    || string.IsNullOrWhiteSpace(emailOptions.FromAddress)))
{
    throw new InvalidOperationException(
        "Для Email:Provider=Smtp нужны Email:Host, Email:UserName, Email:Password и Email:FromAddress.");
}

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info = new OpenApiInfo
        {
            Title = "Bug Tracker API",
            Version = "v1",
            Description = "API системы учёта ошибок."
        };

        return Task.CompletedTask;
    });

    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<BearerOperationTransformer>();
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
    options.ForwardLimit = 1;
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var idText = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (principal is null || !int.TryParse(idText, out var userId))
                {
                    context.Fail("Некорректный идентификатор пользователя.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

                var account = await db.Users
                    .AsNoTracking()
                    .Where(user => user.Id == userId)
                    .Select(user => new
                    {
                        user.Role,
                        user.EmailConfirmed,
                        user.ApprovalStatus
                    })
                    .SingleOrDefaultAsync(context.HttpContext.RequestAborted);

                if (account is null
                    || !account.EmailConfirmed
                    || account.ApprovalStatus != ApprovalStatus.Approved
                    || !principal.IsInRole(account.Role.ToString()))
                {
                    context.Fail("Учётная запись или её роль изменились.");
                }
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();

if (useSmtp)
{
    builder.Services.AddSingleton<IEmailService, SmtpEmailService>();
}
else
{
    builder.Services.AddSingleton<IEmailService, LogEmailService>();
}

builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IEmailTokenService, EmailTokenService>();
builder.Services.AddScoped<IAccountMailer, AccountMailer>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAvatarService, AvatarService>();
builder.Services.AddScoped<ISoftwareService, SoftwareService>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IAttachmentService, AttachmentService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
    var config = app.Configuration;

    await context.Database.MigrateAsync();

    if (app.Environment.IsDevelopment() && config.GetValue<bool>("Seed:Demo"))
    {
        await DbSeeder.SeedAsync(context, passwordHasher, config);
    }

    await DbSeeder.EnsureSystemAdminAsync(
        context,
        passwordHasher,
        config["Seed:AdminName"],
        config["Seed:AdminEmail"],
        config["Seed:AdminPassword"]);
}

app.UseForwardedHeaders();
app.UseExceptionHandler();



app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Bug Tracker API v1"));
}

app.MapControllers();

app.Run();
