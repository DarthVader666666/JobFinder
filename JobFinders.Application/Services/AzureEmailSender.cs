using Azure.Communication.Email;

using JobFinders.Domain.Entities;
using JobFinders.Domain.Interfaces;

using Microsoft.Extensions.Configuration;

namespace JobFinders.Application.Services
{
    public class AzureEmailSender(IConfiguration configuration, IUserManager userManager, ICryptoService cryptoService) : IEmailSender
    {
        private readonly IConfiguration _configuration = configuration;
        private readonly IUserManager _userManager = userManager;
        private readonly ICryptoService _cryptoService = cryptoService;

        public async Task SendNewJobsNotifications(List<int> userIdList, CancellationToken cancellationToken)
        {
            var url = _configuration.GetSection("Cors:Origins").GetChildren()?.LastOrDefault()?.Value;

            await Parallel.ForEachAsync(userIdList, cancellationToken, async (userId ,ct) => 
            {
                if (_userManager.TryGetUserById(userId, out User? user))
                {
                    var email = _cryptoService.Decrypt(user?.Email);
                    var body = $"<a href=\"{url}\">Просмотрите новые вакансии по вашей специальности</a>";
                    await SendEmailAsync(email, "Новые вакансии", body);
                }
            });
        }

        public async Task<bool> SendEmailAsync(string? to, string? subject, string? body)
        {
            var sender = _configuration["AzureEmailSender"];
            var connectionString = _configuration["AzureCommunicationService"];            

            var client = new EmailClient(connectionString);

            EmailSendOperation? operation;

            try
            {
                operation = await client.SendAsync(
                    Azure.WaitUntil.Completed,
                    sender,
                    to,
                    subject,
                    body
                );
            }
            catch
            {
                throw;
            }

            return operation?.Value.Status == EmailSendStatus.Succeeded;
        }
    }
}
