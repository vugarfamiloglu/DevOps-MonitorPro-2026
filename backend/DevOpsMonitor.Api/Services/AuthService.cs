using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DevOpsMonitor.Api.Data.Models;
using Microsoft.IdentityModel.Tokens;

namespace DevOpsMonitor.Api.Services;

public interface IAuthService
{
    string HashPassword(string password);
    bool VerifyPassword(string hash, string password);
    (string Token, DateTime ExpiresAt) IssueToken(User user);
}

public class AuthService : IAuthService
{
    private readonly string _secret;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _expirationDays;

    public AuthService(IConfiguration config)
    {
        _secret = config["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret missing");
        if (_secret.Length < 32)
            throw new InvalidOperationException("Jwt:Secret must be at least 32 characters");
        _issuer = config["Jwt:Issuer"] ?? "DevOpsMonitor";
        _audience = config["Jwt:Audience"] ?? "DevOpsMonitor";
        _expirationDays = int.TryParse(config["Jwt:ExpirationDays"], out var n) ? n : 14;
    }

    public string HashPassword(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);

    public bool VerifyPassword(string hash, string password)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch { return false; }
    }

    public (string Token, DateTime ExpiresAt) IssueToken(User user)
    {
        var expiresAt = DateTime.UtcNow.AddDays(_expirationDays);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("name", user.FullName),
            new Claim("role", user.Role),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: creds);
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
