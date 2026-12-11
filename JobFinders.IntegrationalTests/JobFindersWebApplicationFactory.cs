using JobFinders.Application.Interfaces;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using Xunit;

namespace JobFinders.Tests.Integrational
{
    public class JobFindersWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public Mock<IEmailSender> EmailSenderMock { get; } = new();
        public Mock<IJobFinderManager> JobFinderManagerMock { get; } = new();

        private readonly string _dbPath;

        public string DbPath => _dbPath;

        public JobFindersWebApplicationFactory()
        {
            _dbPath = Path.Combine(Path.GetTempPath(), $"jobfinders_test_{Guid.NewGuid():N}.db");

            Environment.SetEnvironmentVariable("JobFinderDB", $"Data Source={_dbPath}");
            Environment.SetEnvironmentVariable("JwtSecret", "integration-test-secret-key-that-is-long-enough-1234");
            Environment.SetEnvironmentVariable("JwtAudience", "jobfinder-test");
            Environment.SetEnvironmentVariable("JwtIssuer", "jobfinder-test");
            Environment.SetEnvironmentVariable("JwtExpiryMinutes", "60");
            Environment.SetEnvironmentVariable("Email", "recipient@example.com");
            Environment.SetEnvironmentVariable("AesKey", "integration-test-aes-key11111111");
            Environment.SetEnvironmentVariable("AesIV", "integrationAesIV");
        }

        public new HttpClient CreateClient()
        {
            return base.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(EmailSenderMock.Object);
                services.AddSingleton(JobFinderManagerMock.Object);
            });
        }

        public ValueTask InitializeAsync() => ValueTask.CompletedTask;

        public new async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();

            SqliteConnection.ClearAllPools();

            DeleteFileIfExists(_dbPath);
            DeleteFileIfExists($"{_dbPath}-wal");
            DeleteFileIfExists($"{_dbPath}-shm");
        }

        private static void DeleteFileIfExists(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
