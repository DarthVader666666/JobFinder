using JobFinders.Domain.Entities;
using JobFinders.Domain.Models;

namespace JobFinders.Application.Interfaces
{
    public interface IUserManager
    {
        bool TryGetUserByEmail(string email, out User? user);
        bool TryGetUserById(int userId, out User? user);
        User? GetCurrentUser();
        IEnumerable<SuggestedJobs> GetSuggestedJobs();
        Task<bool> RegisterUser(string? email, string? password, string? code);
        Task ConfirmUser(User? user);
        Task<string> GenerateOneTimeCodeAsync(User? user);
        string GenerateOneTimeCode();
        bool IsCodeExpired(User? user, out ConfirmationCode? code);
        string? GetCode(User? user);
        string[]? GetRoleNames(User? user);
        Task<bool> SetAutoSearchSetting(AutoSearchSetting? autoSearchSetting);
        Task<bool> SaveJob(Job? job);
        Task<bool> RemoveSavedJob(Job? job);
        string? Email { get; }
        int UserId { get; }
        AutoSearchSetting? AutoSearchSetting { get; }
        Job[]? SavedJobs { get; }
    }
}
