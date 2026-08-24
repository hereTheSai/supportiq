using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using SupportIQ.Api.Data;
using SupportIQ.Api.Dtos;
using SupportIQ.Api.Services;
using System.ComponentModel.DataAnnotations;
using System.Collections.ObjectModel;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var jwtSecretKey = builder.Configuration["Jwt:SecretKey"]
    ?? throw new InvalidOperationException("JWT secret key is not configured.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is not configured.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is not configured.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSecretKey)),

            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,

            ValidateAudience = true,
            ValidAudience = jwtAudience,

            ValidateLifetime = true,

            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] { }
        }
    });
});

// Add database context
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// Add authentication services
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IAuthService, AuthService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "healthy",
    service = "supportiq-api"
}))
.WithName("GetHealth")
.WithOpenApi();

app.MapPost("/api/auth/register", async (RegisterRequest request, IAuthService authService) =>
{
    // Validate the model state
    var validationResults = new Collection<ValidationResult>();
    if (!Validator.TryValidateObject(request, new ValidationContext(request), validationResults, validateAllProperties: true))
    {
        var errors = validationResults
            .Select(r => r.ErrorMessage)
            .ToArray();
        return Results.ValidationProblem(
            new Dictionary<string, string[]>
            {
                { "Registration", errors }
            });
    }

    try
    {
        var response = await authService.RegisterAsync(request);
        return Results.Created($"/api/users/{response.Id}", new
        {
            id = response.Id,
            email = response.Email,
            name = response.Name
        });
    }
    catch (InvalidOperationException ex) when (ex.Message == "Email already exists")
    {
        return Results.Conflict(new { message = ex.Message });
    }
})
.WithName("Register")
.WithOpenApi();

app.MapPost("/api/auth/login", async (
    LoginRequest request,
    IAuthService authService) =>
{
    var response = await authService.LoginAsync(request);

    if (response is null)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(response);
})
.WithName("Login")
.WithOpenApi();

app.MapGet("/api/users/me", (HttpContext context) =>
{
    return Results.Ok(new
    {
        message = "You are authenticated",
        userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier),
        email = context.User.FindFirstValue(JwtRegisteredClaimNames.Email),
        role = context.User.FindFirstValue(ClaimTypes.Role)
    });
})
.RequireAuthorization()
.WithName("GetCurrentUser")
.WithOpenApi();
app.MapGet("/api/admin/test", (HttpContext context) =>
{
    return Results.Ok(new
    {
        message = "You are authorized as Admin",
        userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier),
        email = context.User.FindFirstValue(JwtRegisteredClaimNames.Email),
        role = context.User.FindFirstValue(ClaimTypes.Role)
    });
})
.RequireAuthorization(policy =>
    policy.RequireRole("Admin"))
.WithName("AdminTest")
.WithOpenApi();

app.Run();

public partial class Program { }