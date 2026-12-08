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
    public class JobSearchBackground(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<JobSearchBackground> logger) : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
        private readonly TimeSpan _daysOffset = TimeSpan.FromDays(int.Parse(configuration["JobSearchBackgroundTimeSpanDays"] ?? "1"));
        private readonly ILogger _logger = logger;

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(JobSearchBackground)} work started");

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

        private async Task Process(
            IJobsSearchService jobFetcher,
            IUnitOfWork unitOfWork,
            AutoSearchSetting setting,
            ConcurrentBag<(int userId, int vacancyCount)> userIdVacancyCountList)
        {
            _logger.LogInformation(
                "Starting auto-search for UserId={UserId}, Speciality='{Speciality}', Location='{Location}'.",
                setting.UserId, setting.Speciality, setting.Location);

            try
            {
                var topSuggestedJobs = unitOfWork.SuggestedJobs.All
                    .Where(x => x.UserId == setting.UserId)
                    .OrderByDescending(x => x.DateSuggested)
                    .Take(20)
                    .AsEnumerable() ?? [];

                var lastSuggestedDate = topSuggestedJobs.FirstOrDefault()?.DateSuggested;
                if (lastSuggestedDate >= TimeService.Today)
                {
                    _logger.LogDebug(
                        "Skipping UserId={UserId}: jobs were already suggested today ({DateSuggested:yyyy-MM-dd HH:mm:ss}).",
                        setting.UserId, lastSuggestedDate);
                    return;
                }

                var topSuggestedJobGroups = topSuggestedJobs.SelectMany(x => x.SuggestedJobGroups!);

                var jobsRequest = new JobsRequest
                {
                    Speciality = setting.Speciality,
                    Location = setting.Location,
                    Sources = setting.Sources,
                };

                var downloadedJobs = ((await jobFetcher.SearchAsync(jobsRequest, null))
                    .WhereTitleContainsSpeciality(setting.Speciality) ?? [])
                    .ToList();

                _logger.LogInformation(
                    "Fetched {DownloadedCount} matching jobs for UserId={UserId} (Speciality='{Speciality}').",
                    downloadedJobs.Count, setting.UserId, setting.Speciality);

                var suggestedJobs = new SuggestedJobs
                {
                    UserId = setting.UserId,
                    DateSuggested = TimeService.Now,
                };

                List<Job> suggestedResult;

                if (topSuggestedJobGroups.Any())
                {
                    var jobComparer = new JobWithSourceComparer(new JobEqualityComparer());
                    var previousJobs = new HashSet<Job>(topSuggestedJobGroups.SelectMany(g => g), jobComparer);

                    suggestedResult = downloadedJobs
                        .Where(job => !previousJobs.Contains(job))
                        .ToList();

                    _logger.LogDebug(
                        "Filtered out {DuplicateCount} previously suggested jobs for UserId={UserId}. New jobs remaining: {NewJobsCount}.",
                        downloadedJobs.Count - suggestedResult.Count, setting.UserId, suggestedResult.Count);
                }
                else
                {
                    suggestedResult = downloadedJobs;
                }

                suggestedJobs.SuggestedJobGroups = suggestedResult.GroupJobs();

                if (suggestedResult.Count > 0)
                {
                    userIdVacancyCountList.Add((setting.UserId, suggestedJobs.SuggestedJobGroups.Length));
                }
                else
                {
                    _logger.LogInformation(
                        "No new unique jobs found for UserId={UserId}.",
                        setting.UserId);
                }

                await unitOfWork.SuggestedJobs.CreateAsync(suggestedJobs);

                setting.NextSearchDate = TimeService.Today.AddDays((int)(setting.DaysSpan ?? 0));
                await unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "Completed auto-search for UserId={UserId}: {JobsCount} jobs ({GroupsCount} job groups) written to DB. Next search scheduled for {NextSearchDate:yyyy-MM-dd}.",
                    setting.UserId,
                    suggestedResult.Count,
                    suggestedJobs.SuggestedJobGroups?.Count() ?? 0,
                    setting.NextSearchDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to process auto-search for UserId={UserId} (Speciality='{Speciality}', Location='{Location}').",
                    setting.UserId, setting.Speciality, setting.Location);
                throw;
            }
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
