using JobFinders.Domain.Models;

namespace JobFinders.Application.Models
{
    public class JobGroup
    {
        public Job[][]? Jobs { get; set; }
        public DateTime? TimeSuggested { get; set; }
    }
}
