using System.Security.Claims;
using Auth.Api.Controllers;
using Auth.Api.ResponseModels;
using Auth.Business.Bos;
using Auth.Business.Interfaces;
using Auth.Common.Enums;
using Auth.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Auth.Tests.Controllers;

[TestFixture]
public class UsersControllerTests
{
    private Mock<IUserService> _userServiceMock = null!;
    private UsersController _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _userServiceMock = new Mock<IUserService>(MockBehavior.Strict);
        _sut = new UsersController(_userServiceMock.Object);
    }

    /// <summary>
    /// Attaches a ClaimsPrincipal (the "logged-in user") to the controller so that
    /// methods reading User.FindFirstValue(...) behave as they would behind [Authorize].
    /// </summary>
    private void SetUser(params Claim[] claims)
    {
        var identity = new ClaimsIdentity(claims, authenticationType: "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        _sut.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
    }

    // ---------- GetAll ----------

    [Test]
    public async Task GetAll_ReturnsOk_WithAllUsersMapped()
    {
        // Arrange
        var bos = new List<UserBo>
        {
            new() { Id = 1, UserName = "alice", Email = "alice@example.com", Role = UserRole.Admin, CreatedAt = new DateTime(2025, 1, 1) },
            new() { Id = 2, UserName = "bob",   Email = "bob@example.com",   Role = UserRole.User,  CreatedAt = new DateTime(2025, 2, 2) }
        };

        _userServiceMock
            .Setup(s => s.GetAllUsersAsync())
            .ReturnsAsync(bos);

        // Act
        var result = await _sut.GetAll();

        // Assert
        var okResult = result as OkObjectResult;
        Assert.That(okResult, Is.Not.Null);
        Assert.That(okResult!.StatusCode, Is.EqualTo(StatusCodes.Status200OK));

        var body = okResult.Value as List<UserResponseModel>;
        Assert.That(body, Is.Not.Null);
        Assert.That(body!, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(body[0].Id, Is.EqualTo(1));
            Assert.That(body[0].UserName, Is.EqualTo("alice"));
            Assert.That(body[0].Role, Is.EqualTo(UserRole.Admin));
            Assert.That(body[1].Id, Is.EqualTo(2));
            Assert.That(body[1].UserName, Is.EqualTo("bob"));
        });
        _userServiceMock.Verify(s => s.GetAllUsersAsync(), Times.Once);
    }

    [Test]
    public async Task GetAll_ReturnsOk_WithEmptyList_WhenNoUsers()
    {
        // Arrange
        _userServiceMock
            .Setup(s => s.GetAllUsersAsync())
            .ReturnsAsync(new List<UserBo>());

        // Act
        var result = await _sut.GetAll();

        // Assert
        var okResult = result as OkObjectResult;
        Assert.That(okResult, Is.Not.Null);
        var body = okResult!.Value as List<UserResponseModel>;
        Assert.That(body, Is.Not.Null);
        Assert.That(body!, Is.Empty);
    }

    // ---------- GetMe ----------

    [Test]
    public async Task GetMe_ReturnsOk_WithCurrentUser_WhenNameIdentifierPresent()
    {
        // Arrange
        SetUser(new Claim(ClaimTypes.NameIdentifier, "42"));

        var userBo = new UserBo
        {
            Id = 42,
            UserName = "alice",
            Email = "alice@example.com",
            Role = UserRole.User,
            CreatedAt = new DateTime(2025, 1, 1)
        };

        _userServiceMock
            .Setup(s => s.GetUserDetailsAsync(42))
            .ReturnsAsync(userBo);

        // Act
        var result = await _sut.GetMe();

        // Assert
        var okResult = result as OkObjectResult;
        Assert.That(okResult, Is.Not.Null);

        var body = okResult!.Value as UserResponseModel;
        Assert.That(body, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(body!.Id, Is.EqualTo(42));
            Assert.That(body.UserName, Is.EqualTo("alice"));
            Assert.That(body.Email, Is.EqualTo("alice@example.com"));
        });
        _userServiceMock.Verify(s => s.GetUserDetailsAsync(42), Times.Once);
    }

    [Test]
    public void GetMe_Throws401_WhenNoUserIdClaim()
    {
        // Arrange: authenticated principal but no id claim
        SetUser();

        // Act + Assert
        var ex = Assert.ThrowsAsync<AuthException>(async () => await _sut.GetMe());
        Assert.That(ex!.StatusCode, Is.EqualTo(401));
        _userServiceMock.Verify(s => s.GetUserDetailsAsync(It.IsAny<int>()), Times.Never);
    }

    [TestCase("not-a-number")]
    [TestCase("0")]
    [TestCase("-5")]
    public void GetMe_Throws401_WhenUserIdIsInvalid(string rawId)
    {
        // Arrange
        SetUser(new Claim(ClaimTypes.NameIdentifier, rawId));

        // Act + Assert
        var ex = Assert.ThrowsAsync<AuthException>(async () => await _sut.GetMe());
        Assert.That(ex!.StatusCode, Is.EqualTo(401));
        _userServiceMock.Verify(s => s.GetUserDetailsAsync(It.IsAny<int>()), Times.Never);
    }
}
