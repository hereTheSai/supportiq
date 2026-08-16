using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using SupportIQ.Api.Data;
using SupportIQ.Api.Dtos;
using SupportIQ.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add database context
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// Add authentication services
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IAuthService, AuthService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "healthy",
    service = "supportiq-api"
}))
.WithName("GetHealth")
.WithOpenApi();

app.MapPost("/api/auth/register", async (RegisterRequest request, IAuthService authService) =>
{
    var user = await authService.RegisterAsync(request);
    return Results.Created($"/api/users/{user.Id}", new
    {
        id = user.Id,
        email = user.Email,
        name = user.Name,
        role = user.Role.ToString(),
        department = user.Department.ToString()
    });
})
.WithName("Register")
.WithOpenApi();

app.Run();

public partial class Program { }
