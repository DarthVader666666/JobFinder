namespace JobFinders.Domain.Interfaces
{
    public interface IEmailSender
    {
        Task<bool> SendEmailAsync(string? to, string? subject, string? body);
        Task SendNewJobsNotifications(List<int> userIdList, CancellationToken cancellationToken = default);
    }
}
