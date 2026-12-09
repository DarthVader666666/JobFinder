namespace JobFinders.Domain.Entities
{
    public class User
    {
        public int UserId { get; set; }
        public bool Confirmed { get; set; } = false;
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public DateTime DateCreated { get; set; }
        public virtual ConfirmationCode? ConfirmationCode { get; set; }
        public virtual AutoSearchSetting? AutoSearchSetting { get; set; }
        public virtual SavedJobs? SavedJobs { get; set; }
        public virtual ICollection<UserRole>? UserRoles { get; set; }
        public virtual ICollection<RefreshToken>? RefreshTokens { get; set; }
        public virtual ICollection<SearchResult>? JobSearchRequests { get; set; }
        public virtual ICollection<SuggestedJobs>? SuggestedJobs { get; set; }
    }
}
