using JobFinders.Domain.Models;

using System.Diagnostics.CodeAnalysis;

namespace JobFinders.Domain.Comparers
{
    internal class JobsGroupComparer : IEqualityComparer<Job[]>
    {
        public bool Equals(Job[]? jg1, Job[]? jg2)
        {
            if (jg1?.GetHashCode() == jg2?.GetHashCode())
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public int GetHashCode([DisallowNull] Job[] jobs)
        {
            var hash = new HashCode();
            Array.ForEach(jobs, job => hash.Add(job.GetHashCode()));

            return hash.ToHashCode();
        }
    }
}
