using JobFinders.Domain.Models;

namespace JobFinders.Domain.Comparers
{
    public sealed class JobWithSourceComparer(IEqualityComparer<Job> baseComparer) : IEqualityComparer<Job>
    {
        public bool Equals(Job? x, Job? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null) return false;

            return string.Equals(x.Source, y.Source, StringComparison.OrdinalIgnoreCase)
                   && baseComparer.Equals(x, y);
        }

        public int GetHashCode(Job obj)
        {
            var sourceHash = obj.Source is null
                ? 0
                : StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Source);

            return HashCode.Combine(sourceHash, baseComparer.GetHashCode(obj));
        }
    }
}
