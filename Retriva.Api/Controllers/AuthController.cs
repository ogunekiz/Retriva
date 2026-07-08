using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Retriva.Api.Data;
using Retriva.Api.Models;
using Retriva.Api.Utils;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Retriva.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
	private readonly RetrivaDbContext _context;
	private readonly IConfiguration _configuration;

	public AuthController(RetrivaDbContext context, IConfiguration configuration)
	{
		_context = context;
		_configuration = configuration;
	}

	[HttpPost("register")]
	public async Task<IActionResult> Register([FromBody] RegisterDto dto)
	{
		if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
			return BadRequest("Bu kullanıcı adı zaten alınmış.");

		var user = new User
		{
			Id = Guid.NewGuid(),
			Username = dto.Username,
			PasswordHash = PasswordHasher.HashPassword(dto.Password),
			UserDepartment = dto.Department,
			Role = UserRole.User
		};

		_context.Users.Add(user);
		await _context.SaveChangesAsync();

		return Ok("Kullanıcı başarıyla kaydedildi.");
	}

	[HttpPost("login")]
	public async Task<IActionResult> Login([FromBody] LoginDto dto)
	{
		var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == dto.Username);

		if (user == null || !PasswordHasher.VerifyPassword(dto.Password, user.PasswordHash))
			return Unauthorized("Kullanıcı adı veya şifre hatalı.");

		var token = GenerateJwtToken(user);

		return Ok(new AuthResponseDto(token, user.Username, user.UserDepartment));
	}

	private string GenerateJwtToken(User user)
	{
		var tokenHandler = new JwtSecurityTokenHandler();
		var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Secret"]!);

		var claims = new List<Claim>
				{
						new(ClaimTypes.NameIdentifier, user.Id.ToString()),
						new(ClaimTypes.Name, user.Username),
						new(ClaimTypes.Role, user.Role.ToString()),
						new("Department", user.UserDepartment.ToString())
				};

		var tokenDescriptor = new SecurityTokenDescriptor
		{
			Subject = new ClaimsIdentity(claims),
			Expires = DateTime.UtcNow.AddHours(4),
			Issuer = _configuration["Jwt:Issuer"],
			Audience = _configuration["Jwt:Audience"],
			SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
		};

		var token = tokenHandler.CreateToken(tokenDescriptor);
		return tokenHandler.WriteToken(token);
	}
}