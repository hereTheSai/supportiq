using SupportIQ.Api.Data.Enums;

namespace SupportIQ.Api.Data.Entities;

public class User
{
    public int Id { get; set; }
    
    public required string Name { get; set; }
    
    public required string Email { get; set; }
    
    public required string PasswordHash { get; set; }
    
    public Role Role { get; set; }
    
    public Department Department { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime UpdatedAt { get; set; }
}
