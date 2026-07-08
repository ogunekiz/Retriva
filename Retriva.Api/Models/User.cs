namespace Retriva.Api.Models;

public class User
{
	public Guid Id { get; set; }
	public string Username { get; set; } = string.Empty;
	public string PasswordHash { get; set; } = string.Empty;
	public Department UserDepartment { get; set; }
	public UserRole Role { get; set; } = UserRole.User;
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}