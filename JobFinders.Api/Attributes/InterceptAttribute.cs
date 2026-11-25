using JobFinders.Api.Extensions;
using JobFinders.Application.Models;
using JobFinders.Domain.Entities;
using JobFinders.Domain.Interfaces;
using JobFinders.Domain.Services;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

using System.Text.Json;

namespace JobFinders.Api.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class InterceptRequestAttribute : Attribute, IFilterFactory
    {
        public bool IsReusable => false;

        public IFilterMetadata CreateInstance(IServiceProvider serviceProvider)
        {
            var unitOfWork = serviceProvider.GetRequiredService<IUnitOfWork>();
            return new InterceptRequestFilter(unitOfWork);
        }
    }

    public class InterceptRequestFilter(IUnitOfWork unitOfWork) : IAsyncActionFilter
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var executedContext = await next();

            if (context is null)
            {
                return;
            }

            var user = context.HttpContext.User;
            var isAuthenticated = user?.Identity?.IsAuthenticated ?? false;

            if (!isAuthenticated)
            {
                return;
            }

            if (context.ActionArguments.Values.OfType<JobsRequest>().FirstOrDefault() is not { } request)
            {
                return;
            }

            if (request is null)
            {
                return;
            }

            var userId = int.Parse(user?.Claims.FirstOrDefault(x => x.Type == "id")?.Value ?? "");

            var searchResult = new SearchResult
            {
                UserId = userId,
                Speciality = request.Speciality,
                Sources = request.Sources,
                TimeSent = TimeService.Now,
            };

            var candidates = await _unitOfWork.SearchResults.All.Where(sr => sr.TimeSent >= TimeService.Today && sr.UserId == userId).ToListAsync();
            var hasEqualResults = candidates.Any(c => (c.Location ?? "") == request.Location 
                && c.Speciality == request.Speciality 
                && (c?.Sources?.Length == request?.Sources?.Length 
                && (c?.Sources?.All(s => request?.Sources?.Contains(s) ?? false) ?? false)));

            if (!hasEqualResults && executedContext.Result is ObjectResult { Value: JobsSearchResult jobsResponse })
            {
                var jobGroups = jobsResponse?.JobGroups?.WhereTitleContainsSpeciality(request?.Speciality);
                var jsonResponse = JsonSerializer.Serialize(jobGroups);
                searchResult.Response = jsonResponse;
                searchResult.Location = request?.Location == string.Empty ? null : request?.Location;

                await _unitOfWork.SearchResults.CreateAsync(searchResult);
                await _unitOfWork.SaveChangesAsync();
            }
        }
    }
}