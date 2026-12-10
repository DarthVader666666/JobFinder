using JobFinders.Application.Interfaces;

namespace JobFinders.Api.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpAccessor;

        public CurrentUserService(IHttpContextAccessor httpAccessor)
        {
            _httpAccessor = httpAccessor;
        }

        public string? Email => _httpAccessor.HttpContext?.User?.Claims.FirstOrDefault(c => c.Type == "email")?.Value;

        public int UserId =>
            int.TryParse(_httpAccessor.HttpContext?.User?.Claims.FirstOrDefault(c => c.Type == "id")?.Value, out var id)
                ? id
                : 0;

        public bool IsAuthenticated => _httpAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;
    }
}
