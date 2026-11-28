using System.Text.Json;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using web.Data;

namespace web.Services;

public class BuildService
{
    private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;
    private readonly ILogger<BuildService> _logger;

    public BuildService(IDbContextFactory<ApplicationDbContext> contextFactory, ILogger<BuildService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task SaveBuildAsync(PCBuild build)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.PCBuilds.Add(build);
        await context.SaveChangesAsync();
    }

    /// <summary>Returns the build if the user owns it or it is public; otherwise null.</summary>
    public async Task<PCBuild?> GetVisibleBuildAsync(int id, string? userId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.PCBuilds
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id && (b.IsPublic || (userId != null && b.UserId == userId)));
    }

    /// <summary>Returns the build only if it belongs to the user; otherwise null.</summary>
    public async Task<PCBuild?> GetOwnedBuildAsync(int id, string userId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.PCBuilds
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);
    }

    public async Task<List<PCBuild>> GetUserBuildsAsync(string userId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.PCBuilds
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
    }

    public async Task<Dictionary<ComponentType, Component>> GetBuildComponentsAsync(PCBuild build)
    {
        var result = new Dictionary<ComponentType, Component>();

        if (string.IsNullOrEmpty(build.ComponentsJson))
            return result;

        try
        {
            var componentIds = JsonSerializer.Deserialize<Dictionary<string, int>>(build.ComponentsJson);
            if (componentIds == null)
                return result;

            await using var context = await _contextFactory.CreateDbContextAsync();

            // Load all components in a single query
            var ids = componentIds.Values.ToList();
            var components = await context.Components
                .Include(c => c.CPUSpec)
                .Include(c => c.GPUSpec)
                .Include(c => c.PSUSpec)
                .Include(c => c.RAMSpec)
                .Include(c => c.MotherboardSpec)
                .Include(c => c.StorageSpec)
                .Include(c => c.CPUCoolerSpec)
                .Include(c => c.CaseSpec)
                .Where(c => ids.Contains(c.Id))
                .ToListAsync();

            foreach (var kvp in componentIds)
            {
                if (Enum.TryParse<ComponentType>(kvp.Key, true, out var componentType))
                {
                    var component = components.FirstOrDefault(c => c.Id == kvp.Value);
                    if (component != null)
                    {
                        result[componentType] = component;
                    }
                }
            }
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Could not parse ComponentsJson of build {BuildId}", build.Id);
        }

        return result;
    }

    /// <summary>Updates the build if it belongs to the user. Returns false otherwise.</summary>
    public async Task<bool> UpdateBuildAsync(PCBuild build, string userId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var existing = await context.PCBuilds.FirstOrDefaultAsync(b => b.Id == build.Id && b.UserId == userId);
        if (existing == null)
            return false;

        existing.Name = build.Name;
        existing.Notes = build.Notes;
        existing.TotalPrice = build.TotalPrice;
        existing.ComponentsJson = build.ComponentsJson;
        existing.IsPublic = build.IsPublic;
        await context.SaveChangesAsync();
        return true;
    }

    /// <summary>Deletes the build if it belongs to the user. Returns false otherwise.</summary>
    public async Task<bool> DeleteBuildAsync(int id, string userId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var build = await context.PCBuilds.FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);
        if (build == null)
            return false;

        context.PCBuilds.Remove(build);
        await context.SaveChangesAsync();
        return true;
    }
}