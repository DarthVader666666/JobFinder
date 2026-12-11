using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

using JobFinders.Api.Models;
using JobFinders.Application.Interfaces;
using JobFinders.DAL;
using JobFinders.Domain.Entities;
using JobFinders.Domain.Models;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

using Xunit;

namespace JobFinders.Tests.Integrational
{
    public class AccountControllerTests : IClassFixture<JobFindersWebApplicationFactory>
    {
        private readonly JobFindersWebApplicationFactory _factory;
        private readonly HttpClient _client;

        // Update to "/api/Account" if your Program.cs uses the "api/{controller}/{action}" route template
        private const string BaseRoute = "/Account";

        public AccountControllerTests(JobFindersWebApplicationFactory factory)
        {
            _factory = factory;
            _client = _factory.CreateClient();
        }

        [Fact]
        public async Task GetAutoSearch_WithoutAuth_ReturnsUnauthorized()
        {
            var response = await _client.GetAsync(
                $"{BaseRoute}/GetAutoSearch",
                TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetAutoSearch_WhenAutoSearchRowIsMissing_ReturnsNotFound()
        {
            var ct = TestContext.Current.CancellationToken;
            var user = await AuthenticateClientAsync("no-autosearch@example.com", ct);

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<JobFinderDbContext>();
                var setting = db.AutoSearchSettings.FirstOrDefault(s => s.UserId == user.UserId);
                if (setting is not null)
                {
                    db.AutoSearchSettings.Remove(setting);
                    await db.SaveChangesAsync(ct);
                }
            }

            var response = await _client.GetAsync($"{BaseRoute}/GetAutoSearch", ct);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }


        [Fact]
        public async Task SetAutoSearch_And_GetAutoSearch_PersistsAndReturnsSetting()
        {
            var ct = TestContext.Current.CancellationToken;
            await AuthenticateClientAsync("autosearch@example.com", ct);

            var request = new AutoSearchSettingRequest
            {
                DaysSpan = 1,
                Enabled = true,
                Location = "Minsk",
                Sources = new[] { "RabotaBy", "PracaBy" },
                Speciality = ".NET"
            };

            var postResponse = await _client.PostAsJsonAsync($"{BaseRoute}/SetAutoSearch", request, ct);
            Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);

            var getResponse = await _client.GetAsync($"{BaseRoute}/GetAutoSearch", ct);
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            var body = await getResponse.Content.ReadFromJsonAsync<AutoSearchSettingResponse>(ct);
            Assert.NotNull(body);
            Assert.Equal(".NET", body.Speciality);
            Assert.True(body.Enabled);
        }

        [Fact]
        public async Task SetAutoSearch_WithInvalidModel_ReturnsBadRequest()
        {
            var ct = TestContext.Current.CancellationToken;
            await AuthenticateClientAsync("invalid-autosearch@example.com", ct);

            var content = new StringContent("{}", Encoding.UTF8, "application/json");
            var response = await _client.PostAsync($"{BaseRoute}/SetAutoSearch", content, ct);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task SaveJob_GetSavedJobs_And_RemoveSavedJob_FullLifecycle()
        {
            var ct = TestContext.Current.CancellationToken;
            await AuthenticateClientAsync("savedjobs@example.com", ct);

            var job = new Job
            {
                Title = "Senior .NET Developer",
                Link = "https://rabota.by"
            };

            // 1. Save job
            var saveResponse = await _client.PostAsJsonAsync($"{BaseRoute}/SaveJob", job, ct);
            Assert.Equal(HttpStatusCode.OK, saveResponse.StatusCode);

            // 2. Verify it appears in GetSavedJobs
            var getResponse = await _client.GetAsync($"{BaseRoute}/GetSavedJobs", ct);
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            var savedJobs = await getResponse.Content.ReadFromJsonAsync<Job[]>(ct);
            Assert.NotNull(savedJobs);
            Assert.Contains(savedJobs, j => j.Link == job.Link);

            // 3. Remove saved job
            var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"{BaseRoute}/RemoveSavedJob")
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(job),
                    Encoding.UTF8,
                    "application/json")
            };
            var deleteResponse = await _client.SendAsync(deleteRequest, ct);
            Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

            // 4. Verify it was removed
            var afterDeleteResponse = await _client.GetAsync($"{BaseRoute}/GetSavedJobs", ct);
            if (afterDeleteResponse.StatusCode == HttpStatusCode.NoContent)
            {
                Assert.Equal(HttpStatusCode.NoContent, afterDeleteResponse.StatusCode);
            }
            else
            {
                Assert.Equal(HttpStatusCode.OK, afterDeleteResponse.StatusCode);
                var remainingJobs = await afterDeleteResponse.Content.ReadFromJsonAsync<Job[]>(ct);
                Assert.True(remainingJobs is null || remainingJobs.Length == 0);
            }
        }

        [Fact]
        public async Task GetSuggestedJobs_ReturnsOk()
        {
            var ct = TestContext.Current.CancellationToken;
            await AuthenticateClientAsync("suggested@example.com", ct);

            var response = await _client.GetAsync($"{BaseRoute}/GetSuggestedJobs", ct);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        private async Task<User> AuthenticateClientAsync(string email, CancellationToken ct)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<JobFinderDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<IUserManager>();

            await db.Database.EnsureCreatedAsync(ct);

            if (!userManager.TryGetUserByEmail(email, out var user) || user is null)
            {
                await userManager.RegisterUser(email, "TestPass123!", "1234");
                userManager.TryGetUserByEmail(email, out user);
                await userManager.ConfirmUser(user);
            }

            var token = GenerateJwt(user!.UserId, email);
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            return user;
        }


        private static string GenerateJwt(int userId, string email)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes("integration-test-secret-key-that-is-long-enough-1234"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim("id", userId.ToString()),
                new Claim("email", email)
            };

            var token = new JwtSecurityToken(
                issuer: "jobfinder-test",
                audience: "jobfinder-test",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(60),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
