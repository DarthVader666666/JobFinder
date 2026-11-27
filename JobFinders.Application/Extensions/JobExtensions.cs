using JobFinders.Domain.Comparers;
using JobFinders.Domain.Models;

namespace JobFinders.Application.Extensions
{
    public static class JobExtensions
    {
        public static IEnumerable<Job>? WhereTitleContainsSpeciality(this IEnumerable<Job>? jobList, string? speciality)
        {
            char[] separators = [' ', '-', '\\', '/', '|', ','];

            IEnumerable<string> getParts(string? line) => line?.ToUpper()?.Split(separators).Where(x => !string.IsNullOrWhiteSpace(x)) ?? [];

            bool predicate(Job job, string speciality)
            {
                var titleParts = getParts(job?.Title);
                var specialityParts = getParts(speciality);
                return titleParts?.Any(tp => specialityParts!.Any(sp => tp.Contains(sp))) ?? false;
            }

            return jobList?.Where(job => predicate(job, speciality!));
        }

        public static Job[][] GroupJobs(this IEnumerable<Job> jobList)
        {
           return jobList
                .DistinctBy(job => job.Link?.ToUpper())
                .OrderBy(job => job, new TimePostedComparer())
                .GroupBy(job => new Job
                {
                    Title = job?.Title,
                    OriginalSalary = new Salary
                    {
                        Currency = job?.OriginalSalary?.Currency,
                        Min = job?.OriginalSalary?.Min,
                        Max = job?.OriginalSalary?.Max,
                    },
                    Company = job?.Company
                }, new JobEqualityComparer())
                .Select(group => group.OrderBy(job => job?.Source).ToArray()).ToArray();
        }
    }
}
