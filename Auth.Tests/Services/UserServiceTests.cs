using Auth.Business.Implementations;
using Auth.Common.Enums;
using Auth.Common.Exceptions;
using Auth.Repository.Dtos;
using Auth.Repository.Interfaces;
using Moq;

namespace Auth.Tests.Services;

[TestFixture]
public class UserServiceTests
{
    private Mock<IUserRepository> _userRepoMock = null!;
    private UserService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _userRepoMock = new Mock<IUserRepository>(MockBehavior.Strict);
        _sut = new UserService(_userRepoMock.Object);
    }

    // =================================================================
    //  GetAllUsersAsync
    // =================================================================

    [Test]
    public async Task GetAllUsersAsync_ReturnsMappedBos_ForAllUsers()
    {
        var dtos = new List<UserDto>
        {
            new() { Id = 1, UserName = "alice", Email = "alice@example.com", PasswordHash = "h1", Role = UserRole.Admin, CreatedAt = new DateTime(2025, 1, 1) },
            new() { Id = 2, UserName = "bob",   Email = "bob@example.com",   PasswordHash = "h2", Role = UserRole.User,  CreatedAt = new DateTime(2025, 2, 2) }
        };
        _userRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(dtos);

        var result = await _sut.GetAllUsersAsync();

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].Id, Is.EqualTo(1));
            Assert.That(result[0].UserName, Is.EqualTo("alice"));
            Assert.That(result[0].Role, Is.EqualTo(UserRole.Admin));
            Assert.That(result[1].Id, Is.EqualTo(2));
            Assert.That(result[1].UserName, Is.EqualTo("bob"));
        });
    }

    [Test]
    public async Task GetAllUsersAsync_ReturnsEmptyList_WhenNoUsers()
    {
        _userRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<UserDto>());

        var result = await _sut.GetAllUsersAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetAllUsersAsync_DoesNotLeakPasswordHash()
    {
        // UserBo deliberately has no PasswordHash property — this guards the contract.
        _userRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<UserDto>
        {
            new() { Id = 1, UserName = "alice", Email = "alice@example.com", PasswordHash = "secret-hash", Role = UserRole.User }
        });

        var result = await _sut.GetAllUsersAsync();

        Assert.That(typeof(Business.Bos.UserBo).GetProperty("PasswordHash"), Is.Null,
            "UserBo must not expose PasswordHash.");
        Assert.That(result, Has.Count.EqualTo(1));
    }

    // =================================================================
    //  GetUserDetailsAsync
    // =================================================================

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(-100)]
    public void GetUserDetailsAsync_Throws400_WhenIdIsNotPositive(int badId)
    {
        var ex = Assert.ThrowsAsync<AuthException>(async () => await _sut.GetUserDetailsAsync(badId));
        Assert.That(ex!.StatusCode, Is.EqualTo(400));
        _userRepoMock.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Test]
    public void GetUserDetailsAsync_Throws404_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByIdAsync(42)).ReturnsAsync((UserDto?)null);

        var ex = Assert.ThrowsAsync<AuthException>(async () => await _sut.GetUserDetailsAsync(42));
        Assert.That(ex!.StatusCode, Is.EqualTo(404));
    }

    [Test]
    public async Task GetUserDetailsAsync_ReturnsMappedBo_WhenUserExists()
    {
        var dto = new UserDto
        {
            Id = 42,
            UserName = "alice",
            Email = "alice@example.com",
            PasswordHash = "h",
            Role = UserRole.User,
            CreatedAt = new DateTime(2025, 1, 1)
        };
        _userRepoMock.Setup(r => r.GetByIdAsync(42)).ReturnsAsync(dto);

        var result = await _sut.GetUserDetailsAsync(42);

        Assert.Multiple(() =>
        {
            Assert.That(result.Id, Is.EqualTo(42));
            Assert.That(result.UserName, Is.EqualTo("alice"));
            Assert.That(result.Email, Is.EqualTo("alice@example.com"));
            Assert.That(result.Role, Is.EqualTo(UserRole.User));
            Assert.That(result.CreatedAt, Is.EqualTo(new DateTime(2025, 1, 1)));
        });
    }
}
