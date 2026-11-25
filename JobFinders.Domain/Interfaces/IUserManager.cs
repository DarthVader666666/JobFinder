using JobFinders.Domain.Entities;

namespace JobFinders.Domain.Interfaces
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
        AutoSearchSetting? GetAutoSearchSetting();
        Task<bool> SetAutoSearchSetting(AutoSearchSetting? autoSearchSetting);
        public string? Email { get; }
        public int UserId { get; }
    }
}
