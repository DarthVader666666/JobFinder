using JobFinders.Domain.Models;

namespace JobFinders.Application.Interfaces
{
    public interface IJwtService
    {
        string GenerateToken(UserResponse? user);
        Task RevokeRefreshToken(int userId);
    }
}
