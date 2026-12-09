using JobFinders.Domain.Models;

namespace JobFinders.Domain.Entities
{
    public class SavedJobs
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public Job[]? SavedJobsJSON { get; set; } = [];
        public DateTime? DateSaved { get; set; }
        public virtual User? User { get; set; }
    }
}
