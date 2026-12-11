using JobFinders.Application.Interfaces;
using JobFinders.Domain.Comparers;
using JobFinders.Domain.Entities;
using JobFinders.Domain.Interfaces;
using JobFinders.Domain.Models;
using JobFinders.Domain.Services;

namespace JobFinders.Application.Services
{
    public class UserManager(IUnitOfWork unitOfWork, ICryptoService cryptoService, ICurrentUserService currentUserService) : IUserManager
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;
        private readonly ICryptoService _cryptoService = cryptoService;
        private readonly ICurrentUserService _currentUserService = currentUserService;

        public bool TryGetUserByEmail(string? email, out User? user)
        {
            var encryptedEmail = _cryptoService.Encrypt(email);
            var userEntity = _unitOfWork.Users.GetBy(encryptedEmail ?? string.Empty);

            if (userEntity is null)
            {
                user = userEntity;
                return false;
            }

            var autosearchSettings = _unitOfWork.AutoSearchSettings.All.FirstOrDefault(ass => ass.UserId == userEntity.UserId);
            userEntity.AutoSearchSetting = autosearchSettings;
            user = userEntity;

            return user is not null;
        }

        public bool TryGetUserById(int userId, out User? user)
        {
            user = _unitOfWork.Users.All.FirstOrDefault(u => u.UserId == userId);
            return user is not null;
        }

        public User? GetCurrentUser()
        {
            var user = _unitOfWork.Users.All.FirstOrDefault(u => u.UserId == UserId);

            if (user is null)
            {
                return null;
            }

            var suggestedJobs = _unitOfWork.SuggestedJobs.All.Where(sj => sj.UserId == user.UserId);
            user.SuggestedJobs = [.. suggestedJobs];

            return user;
        }

        public IEnumerable<SuggestedJobs> GetSuggestedJobs()
        {
            var suggestedJobs = _unitOfWork.SuggestedJobs.All.Where(sj => sj.UserId == UserId);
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

                var savedJobs = new SavedJobs { UserId = user.UserId };
                await _unitOfWork.SavedJobs.CreateAsync(savedJobs);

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

        public async Task<bool> SetAutoSearchSetting(AutoSearchSetting? autoSearchSetting)
        {
            if (User is null)
            {
                return false;
            }

            autoSearchSetting!.UserId = User.UserId;
            autoSearchSetting.NextSearchDate = TimeService.Today.AddDays((int)autoSearchSetting?.DaysSpan!);

            User.AutoSearchSetting = autoSearchSetting;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SaveJob(Job? savedJob)
        {
            var currentUser = User;
            if (currentUser is null || savedJob is null)
            {
                return false;
            }

            if (currentUser.SavedJobs is null)
            {
                currentUser.SavedJobs = new SavedJobs { UserId = currentUser.UserId };
                await _unitOfWork.SavedJobs.CreateAsync(currentUser.SavedJobs);
                await _unitOfWork.SaveChangesAsync();
            }

            var savedJobsList = currentUser.SavedJobs.SavedJobsJSON?.ToList() ?? [];

            if (!savedJobsList.Contains(savedJob))
            {
                savedJobsList.Add(savedJob);
                currentUser.SavedJobs.SavedJobsJSON = savedJobsList.Distinct().ToArray();
                currentUser.SavedJobs.DateSaved = TimeService.Now;

                if (TryGetSameSuggestedJob(savedJob, out Job? suggestedJob))
                {
                    suggestedJob?.Saved = true;
                }

                await _unitOfWork.SaveChangesAsync();
            }

            return true;
        }

        public async Task<bool> RemoveSavedJob(Job? job)
        {
            if (User is null || job is null)
            {
                return false;
            }

            var savedJobs = User.SavedJobs;
            var savedJobsList = savedJobs?.SavedJobsJSON?.ToList();
            var removedJob = savedJobsList?.Find(j => j.Link == job.Link);

            if (removedJob is null)
            {
                return false;
            }

            savedJobsList?.Remove(removedJob!);
            savedJobs?.SavedJobsJSON = savedJobsList?.ToArray();

            if (TryGetSameSuggestedJob(job, out Job? suggestedJob))
            {
                suggestedJob?.Saved = false;
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        private bool TryGetSameSuggestedJob(Job equalJob, out Job? suggestedJob)
        {
            var jobComparer = new JobEqualityComparer();
            suggestedJob = GetSuggestedJobs().SelectMany(sj => sj.SuggestedJobGroups ?? []).SelectMany(jg => jg).FirstOrDefault(job => jobComparer.Equals(equalJob, job));

            if (suggestedJob is not null)
            {
                return true;
            }

            return false;
        }

        public string? Email => _currentUserService.Email;
        public int UserId => _currentUserService.UserId;
        public User? User 
        { 
            get 
            {
                var encryptedEmail = _cryptoService.Encrypt(Email);
                var user = _unitOfWork.Users.GetBy(encryptedEmail ?? string.Empty);

                if (user is null)
                {
                    return null;
                }

                var autoSearchSetting = _unitOfWork.AutoSearchSettings.All.FirstOrDefault(ass => ass.UserId == user.UserId);
                var savedJobs = _unitOfWork.SavedJobs.All.FirstOrDefault(sj => sj.UserId == user.UserId);
                user.AutoSearchSetting = autoSearchSetting;
                user.SavedJobs = savedJobs;

                return user;
            }
        }
        public AutoSearchSetting? AutoSearchSetting => User?.AutoSearchSetting;
        public Job[]? SavedJobs => User?.SavedJobs?.SavedJobsJSON;
    }
}
