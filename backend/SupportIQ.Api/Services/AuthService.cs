using SupportIQ.Api.Data;
using SupportIQ.Api.Data.Entities;
using SupportIQ.Api.Data.Enums;
using SupportIQ.Api.Dtos;

namespace SupportIQ.Api.Services;

public interface IAuthService
{
    Task<User> RegisterAsync(RegisterRequest request);
}

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(ApplicationDbContext dbContext, IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<User> RegisterAsync(RegisterRequest request)
    {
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

        return user;
    }
}
