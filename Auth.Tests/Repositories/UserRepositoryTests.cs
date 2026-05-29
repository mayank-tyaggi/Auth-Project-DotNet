using Auth.Common.Enums;
using Auth.Repository.Data;
using Auth.Repository.Dtos;
using Auth.Repository.Implementations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Auth.Tests.Repositories;

/// <summary>
/// Repository tests run against a real <see cref="AppDbContext"/> backed by a
/// SQLite in-memory database. SQLite (unlike the EF InMemory provider) honours
/// the unique indexes declared in OnModelCreating, so constraint behaviour is
/// exercised faithfully. Each test gets its own fresh, isolated database.
/// </summary>
[TestFixture]
public class UserRepositoryTests
{
    private SqliteConnection _connection = null!;
    private AppDbContext _db = null!;
    private UserRepository _sut = null!;

    [SetUp]
    public void SetUp()
    {
        // A single open connection keeps the in-memory DB alive for the test.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _sut = new UserRepository(_db);
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private async Task<UserDto> SeedUserAsync(
        string userName = "alice",
        string email = "alice@example.com",
        UserRole role = UserRole.User,
        string hash = "hash")
    {
        var dto = new UserDto
        {
            UserName = userName,
            Email = email,
            PasswordHash = hash,
            Role = role,
            CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        return await _sut.AddAsync(dto);
    }

    // =================================================================
    //  AddAsync
    // =================================================================

    [Test]
    public async Task AddAsync_PersistsUser_AndReturnsDtoWithGeneratedId()
    {
        var stored = await SeedUserAsync();

        Assert.That(stored.Id, Is.GreaterThan(0));
        Assert.That(await _db.Users.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task AddAsync_RoundTripsAllFields_IncludingPasswordHash()
    {
        var stored = await SeedUserAsync(role: UserRole.Admin, hash: "secret-hash");

        var fromDb = await _sut.GetByIdAsync(stored.Id);
        Assert.That(fromDb, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(fromDb!.UserName, Is.EqualTo("alice"));
            Assert.That(fromDb.Email, Is.EqualTo("alice@example.com"));
            Assert.That(fromDb.PasswordHash, Is.EqualTo("secret-hash"));
            Assert.That(fromDb.Role, Is.EqualTo(UserRole.Admin));
        });
    }

    [Test]
    public void AddAsync_Throws_WhenDtoIsNull()
    {
        Assert.That(async () => await _sut.AddAsync(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public async Task AddAsync_Throws_OnDuplicateEmail()
    {
        await SeedUserAsync(userName: "alice", email: "dupe@example.com");

        Assert.That(async () => await SeedUserAsync(userName: "bob", email: "dupe@example.com"),
            Throws.TypeOf<DbUpdateException>());
    }

    [Test]
    public async Task AddAsync_Throws_OnDuplicateUserName()
    {
        await SeedUserAsync(userName: "dupe", email: "a@example.com");

        Assert.That(async () => await SeedUserAsync(userName: "dupe", email: "b@example.com"),
            Throws.TypeOf<DbUpdateException>());
    }

    [Test]
    public async Task AddAsync_SetsCreatedAt_WhenLeftAtDefault()
    {
        var dto = new UserDto
        {
            UserName = "alice",
            Email = "alice@example.com",
            PasswordHash = "h",
            Role = UserRole.User
            // CreatedAt left as default(DateTime)
        };

        var stored = await _sut.AddAsync(dto);

        Assert.That(stored.CreatedAt, Is.Not.EqualTo(default(DateTime)));
    }

    // =================================================================
    //  GetByIdAsync
    // =================================================================

    [Test]
    public async Task GetByIdAsync_ReturnsUser_WhenExists()
    {
        var stored = await SeedUserAsync();

        var result = await _sut.GetByIdAsync(stored.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Id, Is.EqualTo(stored.Id));
    }

    [Test]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        var result = await _sut.GetByIdAsync(999);
        Assert.That(result, Is.Null);
    }

    // =================================================================
    //  GetByEmailAsync
    // =================================================================

    [Test]
    public async Task GetByEmailAsync_ReturnsUser_WhenExists()
    {
        await SeedUserAsync(email: "alice@example.com");

        var result = await _sut.GetByEmailAsync("alice@example.com");

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Email, Is.EqualTo("alice@example.com"));
    }

    [Test]
    public async Task GetByEmailAsync_ReturnsNull_WhenNotFound()
    {
        await SeedUserAsync(email: "alice@example.com");

        var result = await _sut.GetByEmailAsync("ghost@example.com");

        Assert.That(result, Is.Null);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public async Task GetByEmailAsync_ReturnsNull_WhenEmailIsBlank(string? email)
    {
        var result = await _sut.GetByEmailAsync(email!);
        Assert.That(result, Is.Null);
    }

    // =================================================================
    //  GetByUserNameAsync
    // =================================================================

    [Test]
    public async Task GetByUserNameAsync_ReturnsUser_WhenExists()
    {
        await SeedUserAsync(userName: "alice");

        var result = await _sut.GetByUserNameAsync("alice");

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.UserName, Is.EqualTo("alice"));
    }

    [Test]
    public async Task GetByUserNameAsync_ReturnsNull_WhenNotFound()
    {
        var result = await _sut.GetByUserNameAsync("ghost");
        Assert.That(result, Is.Null);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public async Task GetByUserNameAsync_ReturnsNull_WhenBlank(string? userName)
    {
        var result = await _sut.GetByUserNameAsync(userName!);
        Assert.That(result, Is.Null);
    }

    // =================================================================
    //  EmailExistsAsync / UserNameExistsAsync
    // =================================================================

    [Test]
    public async Task EmailExistsAsync_ReturnsTrue_WhenPresent()
    {
        await SeedUserAsync(email: "alice@example.com");
        Assert.That(await _sut.EmailExistsAsync("alice@example.com"), Is.True);
    }

    [Test]
    public async Task EmailExistsAsync_ReturnsFalse_WhenAbsent()
    {
        Assert.That(await _sut.EmailExistsAsync("ghost@example.com"), Is.False);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public async Task EmailExistsAsync_ReturnsFalse_WhenBlank(string? email)
    {
        Assert.That(await _sut.EmailExistsAsync(email!), Is.False);
    }

    [Test]
    public async Task UserNameExistsAsync_ReturnsTrue_WhenPresent()
    {
        await SeedUserAsync(userName: "alice");
        Assert.That(await _sut.UserNameExistsAsync("alice"), Is.True);
    }

    [Test]
    public async Task UserNameExistsAsync_ReturnsFalse_WhenAbsent()
    {
        Assert.That(await _sut.UserNameExistsAsync("ghost"), Is.False);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public async Task UserNameExistsAsync_ReturnsFalse_WhenBlank(string? userName)
    {
        Assert.That(await _sut.UserNameExistsAsync(userName!), Is.False);
    }

    // =================================================================
    //  GetAllAsync
    // =================================================================

    [Test]
    public async Task GetAllAsync_ReturnsAllUsers_OrderedById()
    {
        await SeedUserAsync(userName: "alice", email: "alice@example.com");
        await SeedUserAsync(userName: "bob", email: "bob@example.com");
        await SeedUserAsync(userName: "carol", email: "carol@example.com");

        var result = await _sut.GetAllAsync();

        Assert.That(result, Has.Count.EqualTo(3));
        Assert.That(result.Select(u => u.Id), Is.Ordered.Ascending);
    }

    [Test]
    public async Task GetAllAsync_ReturnsEmptyList_WhenNoUsers()
    {
        var result = await _sut.GetAllAsync();
        Assert.That(result, Is.Empty);
    }
}
