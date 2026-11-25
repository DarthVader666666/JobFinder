using JobFinders.Domain.Models;

namespace JobFinders.Api.Extensions
{
    public static class JobExtensions
    {
        public static Job[][]? WhereTitleContainsSpeciality(this Job[][]? jobsGroup, string? speciality)
        {
            char[] separators = [' ', '-', '\\', '/', '|', ','];

            IEnumerable<string> getParts(string? line) => line?.ToUpper()?.Split(separators).Where(x => !string.IsNullOrWhiteSpace(x)) ?? [];

            bool predicate(Job job, string speciality)
            {
                var titleParts = getParts(job?.Title);
                var specialityParts = getParts(speciality);
                return titleParts?.Any(tp => specialityParts!.Any(sp => tp.Contains(sp))) ?? false;
            }

            return jobsGroup?.Where(group => group.Any(job => predicate(job, speciality!))).ToArray();
        }
    }
}
