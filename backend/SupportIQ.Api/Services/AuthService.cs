using Microsoft.EntityFrameworkCore;
using System.Linq;
using SupportIQ.Api.Data;
using SupportIQ.Api.Data.Entities;
using SupportIQ.Api.Data.Enums;
using SupportIQ.Api.Dtos;

namespace SupportIQ.Api.Services;

public interface IAuthService
{
    Task<RegisterResponse> RegisterAsync(RegisterRequest request);

    Task<LoginResponse?> LoginAsync(LoginRequest request);
}

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthService(ApplicationDbContext dbContext,IPasswordHasher passwordHasher,ITokenService tokenService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request)
    {
        // Check for duplicate email
        if (await _dbContext.Users.AnyAsync(u => u.Email == request.Email))
        {
            throw new InvalidOperationException("Email already exists");
        }

        var passwordHash = _passwordHasher.HashPassword(request.Password);

        var user = new User
        {
            Email = request.Email,
            Name = request.Name,
            PasswordHash = passwordHash,
            Role = Role.Employee,
            Department = Department.Engineering,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync();

        return new RegisterResponse
        {
            Id = user.Id,
            Email = user.Email,
            Name = user.Name
        };
    }
    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
{
    var user = await _dbContext.Users
        .SingleOrDefaultAsync(u => u.Email == request.Email);

    if (user is null)
    {
        return null;
    }

    var passwordValid = _passwordHasher.VerifyPassword(
        request.Password,
        user.PasswordHash);

    if (!passwordValid)
    {
        return null;
    }

    var accessToken = _tokenService.GenerateAccessToken(user);

    return new LoginResponse
    {
        AccessToken = accessToken,
        ExpiresIn = 15,
        User = new UserResponse
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role.ToString(),
            Department = user.Department.ToString()
        }
    };
}
}