using CollectPlayAchieve.Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace CollectPlayAchieve.Api.Tests.Data;

internal class StartupMigrationTests : ApiTestBase
{
    [Test]
    public async Task StartingApi_AppliesAllMigrations()
    {
        Factory.StartServer();

        await Assert.That(File.Exists(DatabasePath)).IsTrue();

        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var migrations = dbContext.Database.GetMigrations().Order(StringComparer.Ordinal).ToArray();
        var appliedMigrations = (await dbContext.Database.GetAppliedMigrationsAsync())
            .Order(StringComparer.Ordinal)
            .ToArray();
        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync();

        await Assert.That(migrations.Length).IsGreaterThan(0);
        await Assert.That(appliedMigrations.SequenceEqual(migrations)).IsTrue();
        await Assert.That(pendingMigrations).IsEmpty();
    }

    [Test]
    public async Task StartingApi_UpgradesExistingDatabase_WithoutLosingUsers()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={DatabasePath}")
            .Options;

        await using (var oldDatabase = new AppDbContext(options))
        {
            await oldDatabase
                .Database.GetService<IMigrator>()
                .MigrateAsync("20261114143136_AddIdentitySchema");
            oldDatabase.Users.Add(
                new IdentityUser
                {
                    Id = "existing-user",
                    UserName = "admin",
                    NormalizedUserName = "ADMIN",
                }
            );
            await oldDatabase.SaveChangesAsync();
        }

        Factory.StartServer();

        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await Assert
            .That(await dbContext.Users.AnyAsync(user => user.Id == "existing-user"))
            .IsTrue();
        await Assert.That(await dbContext.DataProtectionKeys.AnyAsync()).IsTrue();
        await Assert.That(await dbContext.Database.GetPendingMigrationsAsync()).IsEmpty();
    }
}
