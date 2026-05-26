using Microsoft.EntityFrameworkCore;
using BowieKnife99BountyBot.Data;
using BowieKnife99BountyBot.Data.Models;

namespace BowieKnife99BountyBot.Services;

public class PointsService
{
    private readonly IDbContextFactory<BotDbContext> _dbFactory;

    public PointsService(IDbContextFactory<BotDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task AwardPointAsync(ulong userId, ulong guildId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var record = await db.Users.FindAsync(userId, guildId);
        if (record is null)
            db.Users.Add(new UserRecord { UserId = userId, GuildId = guildId, Points = 1 });
        else
            record.Points += 1;
        await db.SaveChangesAsync();
    }

    public async Task<List<UserRecord>> GetLeaderboardAsync(ulong guildId, int top = 10)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Users
            .Where(u => u.GuildId == guildId && u.Points > 0)
            .OrderByDescending(u => u.Points)
            .Take(top)
            .ToListAsync();
    }

    public async Task<UserRecord?> GetUserStatsAsync(ulong userId, ulong guildId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Users.FindAsync(userId, guildId);
    }
}
