using JobFinders.Application.Extensions;
using JobFinders.Application.Interfaces;
using JobFinders.Application.Models;
using JobFinders.Domain.Comparers;
using JobFinders.Domain.Entities;
using JobFinders.Domain.Interfaces;
using JobFinders.Domain.Models;
using JobFinders.Domain.Services;

using Microsoft.EntityFrameworkCore;

using System.Collections.Concurrent;

namespace JobFinders.Api.Background
{
    public class JobSearchBackground(IServiceScopeFactory scopeFactory, IConfiguration configuration) : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
        private readonly TimeSpan _daysOffset = TimeSpan.FromDays(int.Parse(configuration["JobSearchBackgroundTimeSpanDays"] ?? "1"));

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var delay = GetDelayUntilNextMidnight();

                try
                {
                    await Task.Delay(delay, cancellationToken);                    
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                await RunOnceAsync(cancellationToken);
            }
        }

        private async Task RunOnceAsync(CancellationToken cancellationToken)
        {
            try
            {
                var userIdVacancyCountList = new ConcurrentBag<(int userId, int vacancyCount)>();   
                using var scope = _scopeFactory.CreateScope();
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var autoSearchSettings = await unitOfWork.AutoSearchSettings.All.Where(ass => ass.Enabled && ass.NextSearchDate >= TimeService.Today).ToListAsync(cancellationToken);

                await Parallel.ForEachAsync(autoSearchSettings, cancellationToken, async (setting, token) => 
                {
                    using var itemScope = _scopeFactory.CreateScope();
                    var scopedUnitOfWork = itemScope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                    var jobFetcher = itemScope.ServiceProvider.GetRequiredService<IJobsSearchService>();

                    var trackedSetting = scopedUnitOfWork.AutoSearchSettings.All.FirstOrDefault(x => x.Id == setting.Id);

                    if (trackedSetting is not null)
                    {
                        await Process(jobFetcher, scopedUnitOfWork, trackedSetting, userIdVacancyCountList);
                    }
                });

                if (!userIdVacancyCountList.IsEmpty)
                {
                    var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                    await emailSender.SendNewJobsNotifications([.. userIdVacancyCountList], cancellationToken);
                }                
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }

        private static async Task Process(IJobsSearchService jobFetcher, IUnitOfWork unitOfWork, AutoSearchSetting setting, ConcurrentBag<(int userId, int vacancyCount)> userIdVacancyCountList)
        {
            var topSuggestedJobs = unitOfWork.SuggestedJobs.All.Where(x => x.UserId == setting.UserId)
                .OrderByDescending(x => x.DateSuggested).Take(20).AsEnumerable() ?? [];

            if (topSuggestedJobs!.FirstOrDefault()?.DateSuggested >= TimeService.Today)
            {
                return;
            }

            var topSuggestedJobGroups = topSuggestedJobs.SelectMany(x => x.SuggestedJobGroups!);

            var jobsRequest = new JobsRequest
            {
                Speciality = setting.Speciality,
                Location = setting.Location,
                Sources = setting.Sources,
            };

            var dowloadedJobs = (await jobFetcher.SearchAsync(jobsRequest, null)).WhereTitleContainsSpeciality(setting.Speciality) ?? [];

            var suggestedJobs = new SuggestedJobs
            {
                UserId = setting.UserId,
                DateSuggested = TimeService.Now,
            };

            IEnumerable<Job> suggestedResult;

            if (topSuggestedJobGroups.Any())
            {
                var jobComparer = new JobWithSourceComparer(new JobEqualityComparer());
                var previousJobs = new HashSet<Job>(topSuggestedJobGroups.SelectMany(g => g), jobComparer);

                suggestedResult = dowloadedJobs.Where(job => !previousJobs.Contains(job));
            }
            else
            {
                suggestedResult = dowloadedJobs;
            }

            if (suggestedResult.Any())
            { 
                userIdVacancyCountList.Add((setting.UserId, suggestedResult.Count()));
            }

            suggestedJobs.SuggestedJobGroups = suggestedResult.GroupJobs();
            await unitOfWork.SuggestedJobs.CreateAsync(suggestedJobs);
            setting.NextSearchDate = TimeService.Today.AddDays((int)(setting.DaysSpan ?? 0));
            await unitOfWork.SaveChangesAsync();
        }

        private TimeSpan GetDelayUntilNextMidnight()
        {
            var now = TimeService.Now;
            var nextMidnight = now.Date.Add(_daysOffset);
            var delay = nextMidnight - now;

            return delay > TimeSpan.Zero ? delay : _daysOffset;
        }
    }
}
