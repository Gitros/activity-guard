using ActivityGuard.Application;
using ActivityGuard.Application.Auth;
using ActivityGuard.Application.Auth.Dtos;
using ActivityGuard.Application.Common.Interfaces;
using ActivityGuard.Infrastructure;
using ActivityGuard.Infrastructure.Persistence;
using ActivityGuard.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// JWT Auth
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()!;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddScoped<ActivityGuard.Api.Middleware.ExceptionHandlingMiddleware>();
builder.Services.AddScoped<ActivityGuard.Api.Middleware.AuditMiddleware>();

// UI origins come from config (Cors:Origins), so the same build works locally and in Docker
var uiOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
    ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("ui", p =>
        p.WithOrigins(uiOrigins)
         .AllowAnyHeader()
         .AllowAnyMethod());
});


var app = builder.Build();

// First run: apply migrations and create the demo account (enabled in Development and in Docker)
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<ActivityGuardDbContext>().Database.MigrateAsync();

    var demoEmail = app.Configuration["DemoAccount:Email"];
    var demoPassword = app.Configuration["DemoAccount:Password"];
    if (!string.IsNullOrWhiteSpace(demoEmail) && !string.IsNullOrWhiteSpace(demoPassword)
        && !await scope.ServiceProvider.GetRequiredService<IUserRepository>().EmailExistsAsync(demoEmail))
    {
        await scope.ServiceProvider.GetRequiredService<AuthService>()
            .RegisterAsync(new RegisterRequest(demoEmail, demoPassword));
    }
}

app.UseSwagger();
    app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseCors("ui");

app.UseMiddleware<ActivityGuard.Api.Middleware.ExceptionHandlingMiddleware>();
app.UseMiddleware<ActivityGuard.Api.Middleware.AuditMiddleware>();

app.UseAuthentication();
app.UseAuthorization();


app.MapControllers();

app.Run();
