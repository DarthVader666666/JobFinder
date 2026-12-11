using JobFinders.Application.Interfaces;
using JobFinders.Application.Services;
using JobFinders.Domain.Entities;
using JobFinders.Domain.Interfaces;
using JobFinders.Domain.Services;

using MockQueryable;

using Moq;

using Xunit;

namespace JobFinders.Tests.UnitTests
{
    public class UserManagerTests
    {
        private readonly List<User> _users = new();
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IRepository<User>> _usersRepoMock;
        private readonly Mock<IRepository<ConfirmationCode>> _confirmationCodesRepoMock;
        private readonly Mock<IRepository<UserRole>> _userRolesRepoMock;
        private readonly Mock<IRepository<AutoSearchSetting>> _autoSearchSettingsRepoMock;
        private readonly Mock<IRepository<SavedJobs>> _savedJobsRepoMock;
        private readonly Mock<ICryptoService> _cryptoService;
        private readonly Mock<ICurrentUserService> _currentUserService;
        private const string userEmail = "user@example.com";
        private const string missingEmail = "missing@example.com";
        private const string newEmail = "new@example.com";
        private const string encryptedEmail = "encrypted_user@example.com";

        public UserManagerTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _usersRepoMock = new Mock<IRepository<User>>();
            _confirmationCodesRepoMock = new Mock<IRepository<ConfirmationCode>>();
            _userRolesRepoMock = new Mock<IRepository<UserRole>>();
            _autoSearchSettingsRepoMock = new Mock<IRepository<AutoSearchSetting>>();
            _savedJobsRepoMock = new Mock<IRepository<SavedJobs>>();
            _cryptoService = new Mock<ICryptoService>();
            _currentUserService = new Mock<ICurrentUserService>();                              

            _unitOfWorkMock.SetupGet(x => x.Users).Returns(_usersRepoMock.Object);
            _unitOfWorkMock.SetupGet(x => x.ConfirmationCodes).Returns(_confirmationCodesRepoMock.Object);
            _unitOfWorkMock.SetupGet(x => x.UserRoles).Returns(_userRolesRepoMock.Object);
            _unitOfWorkMock.SetupGet(x => x.AutoSearchSettings).Returns(_autoSearchSettingsRepoMock.Object);
            _unitOfWorkMock.SetupGet(x => x.SavedJobs).Returns(_savedJobsRepoMock.Object);

            _cryptoService.Setup(x => x.Encrypt(It.IsAny<string>())).Returns((string plainText) => plainText is null ? null : $"encrypted_{plainText}");
            _cryptoService.Setup(x => x.Decrypt(It.IsAny<string>())).Returns((string encryptedText) => encryptedText is null ? null : $"decrypted_{encryptedText}");

            _usersRepoMock
                .SetupGet(x => x.All)
                .Returns(() => _users.BuildMock().AsQueryable());

            _usersRepoMock
                .Setup(x => x.GetBy(It.Is<string>(x => !string.IsNullOrEmpty(x) && x.Equals(encryptedEmail)))).Returns((string encryptedEmail) => new User { Email = encryptedEmail });
        }

        private UserManager CreateManager()
        {
            return new UserManager(_unitOfWorkMock.Object, _cryptoService.Object, _currentUserService.Object);
        }

        [Fact]
        public void TryGetUserByEmail_WhenUserExists_ReturnsTrueAndSetsUser()
        {
            var existingUser = new User { Email = encryptedEmail }; 
            _users.Add(existingUser);                               
            var manager = CreateManager();

            var result = manager.TryGetUserByEmail(userEmail, out User? user);

            Assert.True(result);
            Assert.Equal(existingUser.Email, user?.Email);
        }

        [Fact]
        public void TryGetUserByEmail_WhenUserDoesNotExist_ReturnsFalseAndNullUser()
        {
            var manager = CreateManager();

            var result = manager.TryGetUserByEmail(missingEmail, out User? user);

            Assert.False(result);
            Assert.Null(user);
        }

        [Fact]
        public void TryGetUserByEmail_WhenEmailIsNull()
        {
            var manager = CreateManager();
            var result = manager.TryGetUserByEmail(null, out User? user);

            Assert.False(result);
            Assert.Null(user);
        }

        [Fact]
        public void GetCode_WhenUserIsNull_ThrowsArgumentNullException()
        {
            var manager = CreateManager();

            var exception = Assert.Throws<ArgumentNullException>(() => manager.GetCode(null));

            Assert.Equal("user", exception.ParamName);
        }

        [Fact]
        public void GetCode_WhenConfirmationCodeExists_ReturnsCode()
        {
            var user = new User { UserId = 7 };
            _confirmationCodesRepoMock
                .Setup(x => x.GetBy(It.IsAny<object>()))
                .Returns(new ConfirmationCode { UserId = 7, Code = "1234" });
            var manager = CreateManager();

            var code = manager.GetCode(user);

            Assert.Equal("1234", code);
            _confirmationCodesRepoMock.Verify(x => x.GetBy(user.UserId), Times.Once);
        }

        [Fact]
        public void GetCode_WhenConfirmationCodeNotFound_ReturnsNull()
        {
            var user = new User { UserId = 7 };
            _confirmationCodesRepoMock
                .Setup(x => x.GetBy(It.IsAny<object>()))
                .Returns((ConfirmationCode?)null);
            var manager = CreateManager();

            var code = manager.GetCode(user);

            Assert.Null(code);
        }

        [Fact]
        public async Task RegisterUser_WhenUserAlreadyExists_ReturnsFalseAndDoesNotCreateAnything()
        {
            _users.Add(new User { UserId = 1, Email = encryptedEmail });   
            var manager = CreateManager();

            var result = await manager.RegisterUser(userEmail, "password", "1234");

            Assert.False(result);
            _usersRepoMock.Verify(x => x.CreateAsync(It.IsAny<User>()), Times.Never);
            _confirmationCodesRepoMock.Verify(x => x.CreateAsync(It.IsAny<ConfirmationCode>()), Times.Never);
            _userRolesRepoMock.Verify(x => x.CreateAsync(It.IsAny<UserRole>()), Times.Never);
            _autoSearchSettingsRepoMock.Verify(x => x.CreateAsync(It.IsAny<AutoSearchSetting>()), Times.Never); 
            _unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task RegisterUser_WhenUserIsNew_CreatesUserConfirmationCodeRoleAndSetting()
        {
            const string email = newEmail;
            const string password = "secret";
            const string code = "5678";

            _usersRepoMock
                .Setup(x => x.CreateAsync(It.IsAny<User>()))
                .Callback<User>(u => u.UserId = 42)
                .ReturnsAsync((User u) => u);
            var manager = CreateManager();

            var result = await manager.RegisterUser(email, password, code);

            Assert.True(result);

            var encryptedEmail = _cryptoService.Object.Encrypt(email);
            var encryptedPassword = _cryptoService.Object.Encrypt(password);

            _usersRepoMock.Verify(x => x.CreateAsync(It.Is<User>(u => u.Email == encryptedEmail && u.Password == encryptedPassword)), Times.Once);
            _confirmationCodesRepoMock.Verify(x => x.CreateAsync(It.Is<ConfirmationCode>(c => c.UserId == 42 && c.Code == code)), Times.Once);
            _userRolesRepoMock.Verify(x => x.CreateAsync(It.Is<UserRole>(r => r.UserId == 42)), Times.Once);
            _autoSearchSettingsRepoMock.Verify(x => x.CreateAsync(It.Is<AutoSearchSetting>(s => s.UserId == 42)), Times.Once); 
            _unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Exactly(2));
        }

        [Fact]
        public async Task RegisterUser_SetsConfirmationCodeExpirationToThreeHoursAndOneMinuteFromNow()
        {
            ConfirmationCode? captured = null;
            _usersRepoMock
                .Setup(x => x.CreateAsync(It.IsAny<User>()))
                .Callback<User>(u => u.UserId = 42)
                .ReturnsAsync((User u) => u);
            _confirmationCodesRepoMock
                .Setup(x => x.CreateAsync(It.IsAny<ConfirmationCode>()))
                .Callback<ConfirmationCode>(c => captured = c)
                .ReturnsAsync((ConfirmationCode c) => c);
            var manager = CreateManager();

            await manager.RegisterUser(newEmail, "password", "1234");

            Assert.NotNull(captured);
            Assert.InRange(
                captured!.ExpirationTime,
                TimeService.Now.AddMinutes(1).AddSeconds(-30),
                TimeService.Now.AddMinutes(1).AddSeconds(30));
        }

        [Fact]
        public async Task ConfirmUser_MarksUserConfirmedAndSaves()
        {
            var user = new User { UserId = 1, Confirmed = false };
            _usersRepoMock
                .Setup(x => x.UpdateAsync(It.IsAny<User>()))
                .ReturnsAsync((User u) => u);
            var manager = CreateManager();

            await manager.ConfirmUser(user);

            Assert.True(user.Confirmed);
            _usersRepoMock.Verify(x => x.UpdateAsync(user), Times.Once);
            _unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task GenerateCodeAsync_WhenUserIsNull_ThrowsArgumentNullException()
        {
            var manager = CreateManager();

            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => manager.GenerateOneTimeCodeAsync(null));

            Assert.Equal("user", exception.ParamName);
        }

        [Fact]
        public async Task GenerateCodeAsync_WhenConfirmationCodeNotFound_ThrowsNullReferenceException()
        {
            _confirmationCodesRepoMock
                .Setup(x => x.GetBy(It.IsAny<object>()))
                .Returns((ConfirmationCode?)null);
            var manager = CreateManager();

            await Assert.ThrowsAsync<NullReferenceException>(() => manager.GenerateOneTimeCodeAsync(new User { UserId = 1 }));

            _confirmationCodesRepoMock.Verify(x => x.UpdateAsync(It.IsAny<ConfirmationCode>()), Times.Never);
        }

        [Fact]
        public async Task GenerateCodeAsync_WhenConfirmationCodeExists_ReturnsFourDigitCodeAndRefreshesCode()
        {
            var user = new User { UserId = 1 };
            var existing = new ConfirmationCode { UserId = 1, Code = "old", ExpirationTime = TimeService.Now.AddHours(1) };

            ConfirmationCode? updated = null;
            _confirmationCodesRepoMock
                .Setup(x => x.GetBy(It.IsAny<object>()))
                .Returns(existing);
            _confirmationCodesRepoMock
                .Setup(x => x.UpdateAsync(It.IsAny<ConfirmationCode>()))
                .Callback<ConfirmationCode>(c => updated = c)
                .ReturnsAsync((ConfirmationCode c) => c);
            var manager = CreateManager();

            var code = await manager.GenerateOneTimeCodeAsync(user);

            Assert.Matches(@"^\d{4}$", code);
            Assert.NotNull(updated);
            Assert.Same(existing, updated);
            Assert.Equal(code, updated!.Code);
            Assert.InRange(
                updated.ExpirationTime,
                TimeService.Now.AddMinutes(1).AddSeconds(-30),
                TimeService.Now.AddMinutes(1).AddSeconds(30));

            _unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public void GenerateCode_ReturnsFourDigitCode()
        {
            var manager = CreateManager();

            for (int i = 0; i < 100; i++)
            {
                var code = manager.GenerateOneTimeCode();

                Assert.Matches(@"^\d{4}$", code);
            }
        }

        [Fact]
        public void IsCodeExpired_WhenUserIsNull_ThrowsArgumentNullException()
        {
            var manager = CreateManager();

            var exception = Assert.Throws<ArgumentNullException>(() => manager.IsCodeExpired(null, out _));

            Assert.Equal("user", exception.ParamName);
        }

        [Fact]
        public void IsCodeExpired_WhenNoConfirmationCodeFound_ThrowsNullReferenceException()
        {
            _confirmationCodesRepoMock
                .Setup(x => x.All)
                .Returns(Array.Empty<ConfirmationCode>().AsQueryable());
            var manager = CreateManager();

            Assert.Throws<NullReferenceException>(() => manager.IsCodeExpired(new User { UserId = 1 }, out _));
        }

        [Fact]
        public void IsCodeExpired_WhenCodeExpired_ReturnsTrueAndSetsCode()
        {
            var user = new User { UserId = 1 };
            var codeEntity = new ConfirmationCode { UserId = 1, Code = "1234", ExpirationTime = TimeService.Now.AddMinutes(-1) };
            _confirmationCodesRepoMock
                .Setup(x => x.All)
                .Returns(new[] { codeEntity }.AsQueryable());
            var manager = CreateManager();

            var result = manager.IsCodeExpired(user, out ConfirmationCode? code);

            Assert.True(result);
            Assert.Same(codeEntity, code);
        }

        [Fact]
        public void IsCodeExpired_WhenCodeNotExpired_ReturnsFalse()
        {
            var user = new User { UserId = 1 };
            var codeEntity = new ConfirmationCode { UserId = 1, Code = "1234", ExpirationTime = TimeService.Now.AddHours(5) };
            _confirmationCodesRepoMock
                .Setup(x => x.All)
                .Returns(new[] { codeEntity }.AsQueryable());
            var manager = CreateManager();

            var result = manager.IsCodeExpired(user, out ConfirmationCode? code);

            Assert.False(result);
            Assert.Same(codeEntity, code);
        }
    }
}