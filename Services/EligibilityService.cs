using Microsoft.EntityFrameworkCore;
using BowieKnife99BountyBot.Data;
using BowieKnife99BountyBot.Data.Models;

namespace BowieKnife99BountyBot.Services;

public class EligibilityService
{
    private readonly IDbContextFactory<BotDbContext> _dbFactory;

    public EligibilityService(IDbContextFactory<BotDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task AddUserAsync(ulong userId, ulong guildId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var existing = await db.Users.FindAsync(userId, guildId);
        if (existing is null)
            db.Users.Add(new UserRecord { UserId = userId, GuildId = guildId, IsEligible = true });
        else
            existing.IsEligible = true;
        await db.SaveChangesAsync();
    }

    public async Task RemoveUserAsync(ulong userId, ulong guildId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var existing = await db.Users.FindAsync(userId, guildId);
        if (existing is not null)
        {
            existing.IsEligible = false;
            await db.SaveChangesAsync();
        }
    }

    public async Task ClearPoolAsync(ulong guildId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var users = await db.Users.Where(u => u.GuildId == guildId && u.IsEligible).ToListAsync();
        foreach (var u in users)
            u.IsEligible = false;
        await db.SaveChangesAsync();
    }

    public async Task<List<UserRecord>> GetEligibleUsersAsync(ulong guildId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Users
            .Where(u => u.GuildId == guildId && u.IsEligible)
            .ToListAsync();
    }

    public async Task<bool> IsEligibleAsync(ulong userId, ulong guildId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var record = await db.Users.FindAsync(userId, guildId);
        return record?.IsEligible ?? false;
    }
}
