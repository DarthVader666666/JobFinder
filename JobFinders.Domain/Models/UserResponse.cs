using JobFinders.Domain.Entities;

namespace JobFinders.Domain.Models
{
    public class UserResponse
    {
        public int UserId { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string[]? Roles { get; set; }
        public AutoSearch? AutoSearchSetting { get; set; }
    }

    public class AutoSearch
    {
        public int? DaysSpan { get; set; }
        public string? Speciality { get; set; }
        public string? Location { get; set; }
        public string[]? Sources { get; set; }
        public DateTime? NextSearchDate { get; set; }
        public bool Enabled { get; set; } = false;
    }
}
