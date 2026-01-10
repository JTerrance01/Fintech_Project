using FreelancerFreedom.Core.Entities;

namespace FreelancerFreedom.Application.Common.Interfaces;

public interface IJwtService
{
    string GenerateToken(Guid userId, string email, string? firstName = null);
    string GenerateRefreshToken();
    (Guid userId, string email)? ValidateToken(string token);
    Task<RefreshToken> CreateRefreshTokenAsync(Guid userId);
    Task<RefreshToken?> GetRefreshTokenAsync(string token);
    Task RevokeRefreshTokenAsync(RefreshToken token, string? replacedByToken = null);
    Task RevokeAllUserTokensAsync(Guid userId);
}
