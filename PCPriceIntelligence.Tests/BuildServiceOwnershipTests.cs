using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using web.Data;
using web.Services;

namespace PCPriceIntelligence.Tests;

public class BuildServiceOwnershipTests
{
    private const string Owner = "owner";
    private const string OtherUser = "other";

    private sealed class TestDbContextFactory(DbContextOptions<ApplicationDbContext> options)
        : IDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext() => new(options);
    }

    private readonly TestDbContextFactory _factory;
    private readonly BuildService _service;

    public BuildServiceOwnershipTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _factory = new TestDbContextFactory(options);
        _service = new BuildService(_factory, NullLogger<BuildService>.Instance);
    }

    private async Task<int> AddBuildAsync(string userId, bool isPublic = false)
    {
        await using var context = _factory.CreateDbContext();
        var build = new PCBuild { UserId = userId, Name = "Gaming Build", IsPublic = isPublic, ComponentsJson = "{}" };
        context.PCBuilds.Add(build);
        await context.SaveChangesAsync();
        return build.Id;
    }

    private async Task<PCBuild?> FindAsync(int id)
    {
        await using var context = _factory.CreateDbContext();
        return await context.PCBuilds.FindAsync(id);
    }

    [Fact]
    public async Task GetVisibleBuildAsync_ReturnsOwnPrivateBuild()
    {
        var id = await AddBuildAsync(Owner);

        Assert.NotNull(await _service.GetVisibleBuildAsync(id, Owner));
    }

    [Fact]
    public async Task GetVisibleBuildAsync_HidesOtherUsersPrivateBuild()
    {
        var id = await AddBuildAsync(Owner);

        Assert.Null(await _service.GetVisibleBuildAsync(id, OtherUser));
    }

    [Fact]
    public async Task GetVisibleBuildAsync_ShowsOtherUsersPublicBuild()
    {
        var id = await AddBuildAsync(Owner, isPublic: true);

        Assert.NotNull(await _service.GetVisibleBuildAsync(id, OtherUser));
    }

    [Fact]
    public async Task GetOwnedBuildAsync_ReturnsNullForPublicBuildOfOtherUser()
    {
        var id = await AddBuildAsync(Owner, isPublic: true);

        Assert.Null(await _service.GetOwnedBuildAsync(id, OtherUser));
    }

    [Fact]
    public async Task UpdateBuildAsync_RejectsOtherUser()
    {
        var id = await AddBuildAsync(Owner);

        var updated = await _service.UpdateBuildAsync(new PCBuild { Id = id, Name = "Changed", ComponentsJson = "{}" }, OtherUser);

        Assert.False(updated);
        Assert.Equal("Gaming Build", (await FindAsync(id))!.Name);
    }

    [Fact]
    public async Task UpdateBuildAsync_UpdatesOwnBuild()
    {
        var id = await AddBuildAsync(Owner);

        var updated = await _service.UpdateBuildAsync(new PCBuild { Id = id, Name = "Renamed", ComponentsJson = "{}" }, Owner);

        Assert.True(updated);
        Assert.Equal("Renamed", (await FindAsync(id))!.Name);
    }

    [Fact]
    public async Task DeleteBuildAsync_RejectsOtherUser()
    {
        var id = await AddBuildAsync(Owner);

        Assert.False(await _service.DeleteBuildAsync(id, OtherUser));
        Assert.NotNull(await FindAsync(id));
    }

    [Fact]
    public async Task DeleteBuildAsync_DeletesOwnBuild()
    {
        var id = await AddBuildAsync(Owner);

        Assert.True(await _service.DeleteBuildAsync(id, Owner));
        Assert.Null(await FindAsync(id));
    }
}
