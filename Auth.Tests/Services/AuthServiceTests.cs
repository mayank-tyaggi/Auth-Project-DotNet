using Auth.Business.Bos;
using Auth.Business.Implementations;
using Auth.Common.Enums;
using Auth.Common.Exceptions;
using Auth.Repository.Dtos;
using Auth.Repository.Interfaces;
using Auth.Utilities.Interfaces;
using Auth.Utilities.Models;
using Moq;

namespace Auth.Tests.Services;

[TestFixture]
public class AuthServiceTests
{
    private Mock<IUserRepository> _userRepoMock = null!;
    private Mock<IPasswordHasher> _hasherMock = null!;
    private Mock<IJwtService> _jwtMock = null!;
    private AuthService _sut = null!;

    private static readonly DateTime TokenExpiry = new(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [SetUp]
    public void SetUp()
    {
        _userRepoMock = new Mock<IUserRepository>(MockBehavior.Strict);
        _hasherMock = new Mock<IPasswordHasher>(MockBehavior.Strict);
        _jwtMock = new Mock<IJwtService>(MockBehavior.Strict);
        _sut = new AuthService(_userRepoMock.Object, _hasherMock.Object, _jwtMock.Object);
    }

    // =================================================================
    //  RegisterAsync
    // =================================================================

    [Test]
    public void RegisterAsync_Throws_WhenBoIsNull()
    {
        Assert.That(async () => await _sut.RegisterAsync(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public async Task RegisterAsync_NormalizesEmailAndUserName_BeforeUniquenessChecks()
    {
        // Arrange
        var bo = new RegisterBo
        {
            UserName = "  Alice  ",
            Email = "  ALICE@Example.COM ",
            Password = "Passw0rd",
            Role = UserRole.User
        };

        _userRepoMock.Setup(r => r.EmailExistsAsync("alice@example.com")).ReturnsAsync(false);
        _userRepoMock.Setup(r => r.UserNameExistsAsync("Alice")).ReturnsAsync(false);
        _hasherMock.Setup(h => h.Hash("Passw0rd")).Returns("hashed");
        _userRepoMock.Setup(r => r.AddAsync(It.IsAny<UserDto>()))
            .ReturnsAsync((UserDto d) => { d.Id = 1; return d; });
        _jwtMock.Setup(j => j.GenerateToken(It.IsAny<TokenSubject>()))
            .Returns(new TokenResult("tok", TokenExpiry));

        // Act
        await _sut.RegisterAsync(bo);

        // Assert — normalized values used against the repository
        _userRepoMock.Verify(r => r.EmailExistsAsync("alice@example.com"), Times.Once);
        _userRepoMock.Verify(r => r.UserNameExistsAsync("Alice"), Times.Once);
    }

    [Test]
    public void RegisterAsync_Throws409_WhenEmailAlreadyExists()
    {
        var bo = new RegisterBo { UserName = "alice", Email = "alice@example.com", Password = "Passw0rd" };
        _userRepoMock.Setup(r => r.EmailExistsAsync("alice@example.com")).ReturnsAsync(true);

        var ex = Assert.ThrowsAsync<AuthException>(async () => await _sut.RegisterAsync(bo));
        Assert.That(ex!.StatusCode, Is.EqualTo(409));
        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<UserDto>()), Times.Never);
    }

    [Test]
    public void RegisterAsync_Throws409_WhenUserNameAlreadyExists()
    {
        var bo = new RegisterBo { UserName = "alice", Email = "alice@example.com", Password = "Passw0rd" };
        _userRepoMock.Setup(r => r.EmailExistsAsync("alice@example.com")).ReturnsAsync(false);
        _userRepoMock.Setup(r => r.UserNameExistsAsync("alice")).ReturnsAsync(true);

        var ex = Assert.ThrowsAsync<AuthException>(async () => await _sut.RegisterAsync(bo));
        Assert.That(ex!.StatusCode, Is.EqualTo(409));
        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<UserDto>()), Times.Never);
    }

    [Test]
    public async Task RegisterAsync_HashesPassword_AndPersistsDtoWithHash()
    {
        // Arrange
        var bo = new RegisterBo { UserName = "alice", Email = "alice@example.com", Password = "Passw0rd", Role = UserRole.Admin };

        UserDto? persisted = null;
        _userRepoMock.Setup(r => r.EmailExistsAsync("alice@example.com")).ReturnsAsync(false);
        _userRepoMock.Setup(r => r.UserNameExistsAsync("alice")).ReturnsAsync(false);
        _hasherMock.Setup(h => h.Hash("Passw0rd")).Returns("HASHED_VALUE");
        _userRepoMock.Setup(r => r.AddAsync(It.IsAny<UserDto>()))
            .Callback<UserDto>(d => persisted = d)
            .ReturnsAsync((UserDto d) => { d.Id = 7; return d; });
        _jwtMock.Setup(j => j.GenerateToken(It.IsAny<TokenSubject>()))
            .Returns(new TokenResult("tok", TokenExpiry));

        // Act
        await _sut.RegisterAsync(bo);

        // Assert
        Assert.That(persisted, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(persisted!.PasswordHash, Is.EqualTo("HASHED_VALUE"));
            Assert.That(persisted.UserName, Is.EqualTo("alice"));
            Assert.That(persisted.Email, Is.EqualTo("alice@example.com"));
            Assert.That(persisted.Role, Is.EqualTo(UserRole.Admin));
        });
        _hasherMock.Verify(h => h.Hash("Passw0rd"), Times.Once);
    }

    [Test]
    public async Task RegisterAsync_ReturnsAuthResult_WithTokenAndStoredUserDetails()
    {
        // Arrange
        var bo = new RegisterBo { UserName = "alice", Email = "alice@example.com", Password = "Passw0rd", Role = UserRole.User };

        TokenSubject? subject = null;
        _userRepoMock.Setup(r => r.EmailExistsAsync("alice@example.com")).ReturnsAsync(false);
        _userRepoMock.Setup(r => r.UserNameExistsAsync("alice")).ReturnsAsync(false);
        _hasherMock.Setup(h => h.Hash("Passw0rd")).Returns("hashed");
        _userRepoMock.Setup(r => r.AddAsync(It.IsAny<UserDto>()))
            .ReturnsAsync((UserDto d) => { d.Id = 99; return d; });
        _jwtMock.Setup(j => j.GenerateToken(It.IsAny<TokenSubject>()))
            .Callback<TokenSubject>(s => subject = s)
            .Returns(new TokenResult("jwt-token", TokenExpiry));

        // Act
        var result = await _sut.RegisterAsync(bo);

        // Assert — result carries token + user details
        Assert.Multiple(() =>
        {
            Assert.That(result.Token, Is.EqualTo("jwt-token"));
            Assert.That(result.ExpiresAt, Is.EqualTo(TokenExpiry));
            Assert.That(result.UserName, Is.EqualTo("alice"));
            Assert.That(result.Email, Is.EqualTo("alice@example.com"));
            Assert.That(result.Role, Is.EqualTo(UserRole.User));
        });
        // token subject was built from the stored user
        Assert.That(subject, Is.Not.Null);
        Assert.That(subject!.UserId, Is.EqualTo(99));
    }

    // =================================================================
    //  LoginAsync
    // =================================================================

    [Test]
    public void LoginAsync_Throws_WhenBoIsNull()
    {
        Assert.That(async () => await _sut.LoginAsync(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public async Task LoginAsync_NormalizesEmail_BeforeLookup()
    {
        var bo = new LoginBo { Email = "  ALICE@Example.COM ", Password = "Passw0rd" };
        _userRepoMock.Setup(r => r.GetByEmailAsync("alice@example.com"))
            .ReturnsAsync(new UserDto { Id = 1, UserName = "alice", Email = "alice@example.com", PasswordHash = "h", Role = UserRole.User });
        _hasherMock.Setup(h => h.Verify("Passw0rd", "h")).Returns(true);
        _jwtMock.Setup(j => j.GenerateToken(It.IsAny<TokenSubject>())).Returns(new TokenResult("tok", TokenExpiry));

        await _sut.LoginAsync(bo);

        _userRepoMock.Verify(r => r.GetByEmailAsync("alice@example.com"), Times.Once);
    }

    [Test]
    public void LoginAsync_Throws401_WhenEmailNotFound()
    {
        var bo = new LoginBo { Email = "ghost@example.com", Password = "Passw0rd" };
        _userRepoMock.Setup(r => r.GetByEmailAsync("ghost@example.com")).ReturnsAsync((UserDto?)null);

        var ex = Assert.ThrowsAsync<AuthException>(async () => await _sut.LoginAsync(bo));
        Assert.That(ex!.StatusCode, Is.EqualTo(401));
    }

    [Test]
    public void LoginAsync_Throws401_WhenPasswordInvalid()
    {
        var bo = new LoginBo { Email = "alice@example.com", Password = "wrong" };
        _userRepoMock.Setup(r => r.GetByEmailAsync("alice@example.com"))
            .ReturnsAsync(new UserDto { Id = 1, Email = "alice@example.com", PasswordHash = "h", UserName = "alice" });
        _hasherMock.Setup(h => h.Verify("wrong", "h")).Returns(false);

        var ex = Assert.ThrowsAsync<AuthException>(async () => await _sut.LoginAsync(bo));
        Assert.That(ex!.StatusCode, Is.EqualTo(401));
        _jwtMock.Verify(j => j.GenerateToken(It.IsAny<TokenSubject>()), Times.Never);
    }

    [Test]
    public async Task LoginAsync_ReturnsAuthResult_WhenCredentialsValid()
    {
        var stored = new UserDto
        {
            Id = 5,
            UserName = "alice",
            Email = "alice@example.com",
            PasswordHash = "h",
            Role = UserRole.Admin
        };
        var bo = new LoginBo { Email = "alice@example.com", Password = "Passw0rd" };

        _userRepoMock.Setup(r => r.GetByEmailAsync("alice@example.com")).ReturnsAsync(stored);
        _hasherMock.Setup(h => h.Verify("Passw0rd", "h")).Returns(true);
        _jwtMock.Setup(j => j.GenerateToken(It.IsAny<TokenSubject>()))
            .Returns(new TokenResult("jwt-token", TokenExpiry));

        var result = await _sut.LoginAsync(bo);

        Assert.Multiple(() =>
        {
            Assert.That(result.Token, Is.EqualTo("jwt-token"));
            Assert.That(result.ExpiresAt, Is.EqualTo(TokenExpiry));
            Assert.That(result.UserName, Is.EqualTo("alice"));
            Assert.That(result.Email, Is.EqualTo("alice@example.com"));
            Assert.That(result.Role, Is.EqualTo(UserRole.Admin));
        });
    }
}
