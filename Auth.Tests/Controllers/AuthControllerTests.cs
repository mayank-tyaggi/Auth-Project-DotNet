using Auth.Api.Controllers;
using Auth.Api.RequestModels;
using Auth.Api.ResponseModels;
using Auth.Business.Bos;
using Auth.Business.Interfaces;
using Auth.Common.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Auth.Tests.Controllers;

[TestFixture]
public class AuthControllerTests
{
    private Mock<IAuthService> _authServiceMock = null!;
    private AuthController _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _authServiceMock = new Mock<IAuthService>(MockBehavior.Strict);
        _sut = new AuthController(_authServiceMock.Object);
    }

    // ---------- Register ----------

    [Test]
    public async Task Register_ReturnsCreated_WithMappedResponse()
    {
        // Arrange
        var request = new RegisterRequestModel
        {
            UserName = "alice",
            Email = "alice@example.com",
            Password = "Passw0rd",
            Role = UserRole.User
        };

        var resultBo = new AuthResultBo
        {
            Token = "jwt-token",
            ExpiresAt = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UserName = "alice",
            Email = "alice@example.com",
            Role = UserRole.User
        };

        _authServiceMock
            .Setup(s => s.RegisterAsync(It.IsAny<RegisterBo>()))
            .ReturnsAsync(resultBo);

        // Act
        var result = await _sut.Register(request);

        // Assert
        var objectResult = result as ObjectResult;
        Assert.That(objectResult, Is.Not.Null);
        Assert.That(objectResult!.StatusCode, Is.EqualTo(StatusCodes.Status201Created));

        var body = objectResult.Value as AuthResponseModel;
        Assert.That(body, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(body!.Token, Is.EqualTo("jwt-token"));
            Assert.That(body.ExpiresAt, Is.EqualTo(resultBo.ExpiresAt));
            Assert.That(body.UserName, Is.EqualTo("alice"));
            Assert.That(body.Email, Is.EqualTo("alice@example.com"));
            Assert.That(body.Role, Is.EqualTo(UserRole.User));
        });
    }

    [Test]
    public async Task Register_MapsRequestToBo_BeforeCallingService()
    {
        // Arrange
        var request = new RegisterRequestModel
        {
            UserName = "bob",
            Email = "bob@example.com",
            Password = "Secret1",
            Role = UserRole.Admin
        };

        RegisterBo? captured = null;
        _authServiceMock
            .Setup(s => s.RegisterAsync(It.IsAny<RegisterBo>()))
            .Callback<RegisterBo>(bo => captured = bo)
            .ReturnsAsync(new AuthResultBo());

        // Act
        await _sut.Register(request);

        // Assert
        Assert.That(captured, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(captured!.UserName, Is.EqualTo("bob"));
            Assert.That(captured.Email, Is.EqualTo("bob@example.com"));
            Assert.That(captured.Password, Is.EqualTo("Secret1"));
            Assert.That(captured.Role, Is.EqualTo(UserRole.Admin));
        });
        _authServiceMock.Verify(s => s.RegisterAsync(It.IsAny<RegisterBo>()), Times.Once);
    }

    [Test]
    public void Register_PropagatesServiceException()
    {
        // Arrange
        var request = new RegisterRequestModel { Email = "dupe@example.com" };
        _authServiceMock
            .Setup(s => s.RegisterAsync(It.IsAny<RegisterBo>()))
            .ThrowsAsync(new Common.Exceptions.AuthException("Email already in use.", 409));

        // Act + Assert
        Assert.That(async () => await _sut.Register(request),
            Throws.TypeOf<Common.Exceptions.AuthException>());
    }

    // ---------- Login ----------

    [Test]
    public async Task Login_ReturnsOk_WithMappedResponse()
    {
        // Arrange
        var request = new LoginRequestModel
        {
            Email = "alice@example.com",
            Password = "Passw0rd"
        };

        var resultBo = new AuthResultBo
        {
            Token = "jwt-token",
            ExpiresAt = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UserName = "alice",
            Email = "alice@example.com",
            Role = UserRole.User
        };

        _authServiceMock
            .Setup(s => s.LoginAsync(It.IsAny<LoginBo>()))
            .ReturnsAsync(resultBo);

        // Act
        var result = await _sut.Login(request);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.That(okResult, Is.Not.Null);
        Assert.That(okResult!.StatusCode, Is.EqualTo(StatusCodes.Status200OK));

        var body = okResult.Value as AuthResponseModel;
        Assert.That(body, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(body!.Token, Is.EqualTo("jwt-token"));
            Assert.That(body.Email, Is.EqualTo("alice@example.com"));
            Assert.That(body.Role, Is.EqualTo(UserRole.User));
        });
    }

    [Test]
    public async Task Login_MapsRequestToBo_BeforeCallingService()
    {
        // Arrange
        var request = new LoginRequestModel
        {
            Email = "alice@example.com",
            Password = "Passw0rd"
        };

        LoginBo? captured = null;
        _authServiceMock
            .Setup(s => s.LoginAsync(It.IsAny<LoginBo>()))
            .Callback<LoginBo>(bo => captured = bo)
            .ReturnsAsync(new AuthResultBo());

        // Act
        await _sut.Login(request);

        // Assert
        Assert.That(captured, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(captured!.Email, Is.EqualTo("alice@example.com"));
            Assert.That(captured.Password, Is.EqualTo("Passw0rd"));
        });
        _authServiceMock.Verify(s => s.LoginAsync(It.IsAny<LoginBo>()), Times.Once);
    }

    [Test]
    public void Login_PropagatesServiceException_OnInvalidCredentials()
    {
        // Arrange
        var request = new LoginRequestModel { Email = "alice@example.com", Password = "wrong" };
        _authServiceMock
            .Setup(s => s.LoginAsync(It.IsAny<LoginBo>()))
            .ThrowsAsync(new Common.Exceptions.AuthException("Invalid credentials.", 401));

        // Act + Assert
        Assert.That(async () => await _sut.Login(request),
            Throws.TypeOf<Common.Exceptions.AuthException>());
    }
}
