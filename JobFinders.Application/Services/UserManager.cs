using JobFinders.Domain.Entities;
using JobFinders.Domain.Interfaces;
using JobFinders.Domain.Services;

using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace JobFinders.Application.Services
{
    public class UserManager(IUnitOfWork unitOfWork, ICryptoService cryptoService, IHttpContextAccessor httpAccessor) : IUserManager
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;
        private readonly ICryptoService _cryptoService = cryptoService;
        private readonly IHttpContextAccessor _httpAccessor = httpAccessor;

        public bool TryGetUserByEmail(string? email, out User? user)
        {
            var encryptedEmail = _cryptoService.Encrypt(email);
            user = _unitOfWork.Users.All.Include(u => u.AutoSearchSetting).FirstOrDefault(u => u.Email == (encryptedEmail ?? string.Empty));

            return user is not null;
        }

        public bool TryGetUserById(int userId, out User? user)
        {
            user = _unitOfWork.Users.All.FirstOrDefault(u => u.UserId == userId );
            return user is not null;
        }

        public User? GetCurrentUser()
        {
            var user = _unitOfWork.Users.All.Include(u => u.SuggestedJobs).FirstOrDefault(u => u.UserId == UserId);
            return user;
        }

        public IEnumerable<SuggestedJobs> GetSuggestedJobs()
        {
            var suggestedJobs = _unitOfWork.Users.All.Include(u => u.SuggestedJobs).FirstOrDefault(u => u.UserId == UserId)?.SuggestedJobs;
            return suggestedJobs ?? Enumerable.Empty<SuggestedJobs>();
        }

        public string[]? GetRoleNames(User? user)
        {
            if (user is null || user?.UserRoles?.Count == 0)
            {
                return null;
            }

            var roleIds = user?.UserRoles?.Select(ur => ur.RoleId) ?? [];
            var roleNames = _unitOfWork.Roles.All.Where(role => roleIds.Contains(role.RoleId)).Select(ur => ur.RoleName);

            return roleNames.ToArray() as string[];
        }

        public string? GetCode(User? user)
        {
            ArgumentNullException.ThrowIfNull(user);
            return _unitOfWork.ConfirmationCodes.GetBy(user.UserId)?.Code;
        }

        public async Task<bool> RegisterUser(string? email, string? password, string? code)
        {
            if (TryGetUserByEmail(email, out User? user))
            {
                return false;
            }
            else
            {
                var encryptedEmail = _cryptoService.Encrypt(email);
                var encryptedPassword = _cryptoService.Encrypt(password);

                user = new User { Email = encryptedEmail, Password = encryptedPassword, DateCreated = TimeService.Now };
                await _unitOfWork.Users.CreateAsync(user);
                await _unitOfWork.SaveChangesAsync();

                var confirmationCode = new ConfirmationCode { UserId = user.UserId, Code = code, ExpirationTime = TimeService.Now.AddMinutes(1) };
                await _unitOfWork.ConfirmationCodes.CreateAsync(confirmationCode);

                var userRole = new UserRole { UserId = user.UserId };
                await _unitOfWork.UserRoles.CreateAsync(userRole);

                var autoSearchSetting = new AutoSearchSetting { UserId = user.UserId };
                await _unitOfWork.AutoSearchSettings.CreateAsync(autoSearchSetting);

                await _unitOfWork.SaveChangesAsync();

                return true;
            }
        }

        public async Task ConfirmUser(User? user)
        {
            user?.Confirmed = true;
            await _unitOfWork.Users.UpdateAsync(user!);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<string> GenerateOneTimeCodeAsync(User? user)
        {
            ArgumentNullException.ThrowIfNull(user);

            var code = GenerateOneTimeCode();
            var confirmationCode = _unitOfWork.ConfirmationCodes.GetBy(user.UserId) ?? throw new NullReferenceException("Код подтверждения не найден");
            confirmationCode.ExpirationTime = TimeService.Now.AddMinutes(1);
            confirmationCode.Code = code;
            await _unitOfWork.ConfirmationCodes.UpdateAsync(confirmationCode);
            await _unitOfWork.SaveChangesAsync();

            return code;
        }

        public string GenerateOneTimeCode()
        {
            var random = new Random();
            var code = random.Next(0, 10000).ToString("D4");

            return code;
        }

        public bool IsCodeExpired(User? user, out ConfirmationCode? code)
        {
            ArgumentNullException.ThrowIfNull(user);

            code = _unitOfWork.ConfirmationCodes.All.FirstOrDefault(x => x.UserId == user.UserId) ?? throw new NullReferenceException("Не найден ConfirmationCode");
            var now = TimeService.Now;
            var expirationTime = code.ExpirationTime;

            return now >= expirationTime;
        }

        public AutoSearchSetting? GetAutoSearchSetting()
        {
            if (TryGetUserByEmail(Email, out User? user))
            {
                return user?.AutoSearchSetting;
            }

            return null;
        }

        public async Task<bool> SetAutoSearchSetting(AutoSearchSetting? autoSearchSetting)
        {
            if (TryGetUserByEmail(Email, out User? user))
            {
                autoSearchSetting!.UserId = user!.UserId;
                autoSearchSetting.NextSearchDate = TimeService.Today.AddDays((int)autoSearchSetting?.DaysSpan!);

                user!.AutoSearchSetting = autoSearchSetting;
                await _unitOfWork.SaveChangesAsync();
                return true;
            }

            return false;
        }

        public string? Email => _cryptoService.Decrypt(_httpAccessor.HttpContext.User.Claims.FirstOrDefault(c => c.Type == "email")?.Value);
        public int UserId => int.Parse(_httpAccessor.HttpContext.User.Claims.FirstOrDefault(c => c.Type == "id")?.Value ?? "0");
    }
}
