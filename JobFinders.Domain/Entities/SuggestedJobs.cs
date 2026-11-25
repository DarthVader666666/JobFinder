using JobFinders.Domain.Models;

namespace JobFinders.Domain.Entities
{
    public class SuggestedJobs
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public Job[][]? SuggestedJobGroups { get; set; }
        public DateTime DateSuggested { get; set; }
        public virtual User? User { get; set; }
    }
}
