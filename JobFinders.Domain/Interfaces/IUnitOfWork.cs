using JobFinders.Domain.Entities;

namespace JobFinders.Domain.Interfaces
{
    public interface IUnitOfWork
    {
        IRepository<User> Users { get; set; }
        IRepository<Role> Roles { get; set; }
        IRepository<UserRole> UserRoles { get; set; }
        IRepository<ConfirmationCode> ConfirmationCodes { get; set; }
        IRepository<RefreshToken> RefreshTokens { get; set; }
        IRepository<SearchResult> SearchResults { get; set; }
        IRepository<AutoSearchSetting> AutoSearchSettings { get; set; }
        IRepository<SuggestedJobs> SuggestedJobs { get; set; }
        IRepository<SavedJobs> SavedJobs { get; set; }
        Task<int> SaveChangesAsync();
    }
}
