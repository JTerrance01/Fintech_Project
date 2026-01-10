namespace FreelancerFreedom.Application.Common.Interfaces;

public interface IJwtService
{
    string GenerateToken(Guid userId, string email, string? firstName = null);
    string GenerateRefreshToken();
    (Guid userId, string email)? ValidateToken(string token);
}
