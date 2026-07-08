namespace Retriva.Api.Models;

public record RegisterDto(string Username, string Password, Department Department);
public record LoginDto(string Username, string Password);
public record AuthResponseDto(string Token, string Username, Department Department);