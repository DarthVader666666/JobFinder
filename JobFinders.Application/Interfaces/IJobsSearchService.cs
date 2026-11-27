using JobFinders.Application.Models;
using JobFinders.Domain.Models;

using System.Collections.Concurrent;

namespace JobFinders.Application.Interfaces
{
    public interface IJobsSearchService
    {
        Task<IEnumerable<Job>> SearchAsync(JobsRequest? request, ConcurrentBag<Job>? responseList = null, CancellationToken cancellationToken = default);
    }
}
