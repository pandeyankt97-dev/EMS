namespace EMS.Core.DTOs;

public record RegisterRequest(string FullName, string Email, string Password);
public class LoginRequest
{
    public string? Email { get; set; }
    public string? UserName { get; set; }
    public string Password { get; set; } = "";
}


public record AuthResponse(string Token, string Email, string Role, int? EmployeeId);
