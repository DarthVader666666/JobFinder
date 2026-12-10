using Azure.Communication.Email;

using JobFinders.Application.Interfaces;
using JobFinders.Domain.Entities;

using Microsoft.Extensions.Configuration;

namespace JobFinders.Application.Services
{
    public class AzureEmailSender(IConfiguration configuration, IUserManager userManager, ICryptoService cryptoService) : IEmailSender
    {
        private readonly IConfiguration _configuration = configuration;
        private readonly IUserManager _userManager = userManager;
        private readonly ICryptoService _cryptoService = cryptoService;

        public async Task SendNewJobsNotifications(List<(int userId, int vacancyCount)> userIdVacancyCountList, CancellationToken cancellationToken)
        {
            var url = _configuration.GetSection("Cors:Origins").GetChildren()?.LastOrDefault()?.Value;

            await Parallel.ForEachAsync(userIdVacancyCountList, cancellationToken, async (tuple, ct) => 
            {
                if (_userManager.TryGetUserById(tuple.userId, out User? user))
                {
                    var email = _cryptoService.Decrypt(user?.Email);
                    var body =
                        $"<a href=\"{url}\" style=\"text-decoration: none; display: inline-block;\">" +
                            "<div style=\"" +
                                "background-color: #00426e;" +
                                "border: solid 2px lightgray;" +
                                "border-radius: 10px;" +
                                "width: 250px;" +
                                "height: 150px;" +
                                "text-align: center;" +
                                "padding: 10px;" +
                                "box-sizing: border-box;\">" +
                                    "<div style=\"font-size: 1.6rem; color: #10b981; padding: 5px;\">Find Your Job</div>" +
                                    "<div style=\"color: white;\">Найдено новых вакансий:</div>" +
                                    $"<h1 style=\"color: lightgray; margin: 10px 0;\">{tuple.vacancyCount}</h1>" +
                            "</div>" +
                        "</a>";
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
