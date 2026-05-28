using Auth.Repository.Entities;
using Microsoft.EntityFrameworkCore;

namespace Auth.Repository.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<UserEntity> Users => Set<UserEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.ToTable("Users");
            entity.HasIndex(u => u.Email).IsUnique();
            entity.HasIndex(u => u.UserName).IsUnique();

            // Role is validated at the model boundary (RegisterRequestModel.[EnumDataType]).
            // The DB stores the underlying int — no domain knowledge leaks into the schema.
            entity.Property(u => u.Role).IsRequired();
        });
    }
}
