using Microsoft.EntityFrameworkCore;
using Discord.WebSocket;
using BowieKnife99BountyBot.Data;
using BowieKnife99BountyBot.Data.Models;

namespace BowieKnife99BountyBot.Services;

public class ClaimAttempt
{
    public ulong ClaimerUserId { get; set; }
    public HashSet<ulong> Validators { get; set; } = new();
}

public class BountyService
{
    private readonly IDbContextFactory<BotDbContext> _dbFactory;
    private readonly EligibilityService _eligibility;
    private readonly PointsService _points;

    // In-memory claim state keyed by guild ID
    private readonly Dictionary<ulong, ClaimAttempt> _activeClaimsMap = new();
    private readonly SemaphoreSlim _lock = new(1, 1);

    public BountyService(IDbContextFactory<BotDbContext> dbFactory, EligibilityService eligibility, PointsService points)
    {
        _dbFactory = dbFactory;
        _eligibility = eligibility;
        _points = points;
    }

    public async Task<BountyRecord?> GetActiveBountyAsync(ulong guildId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Bounties
            .Where(b => b.GuildId == guildId && b.Status == "Active")
            .FirstOrDefaultAsync();
    }

    public async Task<(bool Success, string Message, BountyRecord? Bounty)> RollBountyAsync(
        ulong guildId, ulong channelId)
    {
        var active = await GetActiveBountyAsync(guildId);
        if (active is not null)
            return (false, $"🎯 bowie knife99 already has <@{active.TargetUserId}> in their sights. Claim the bounty first!", null);

        var eligible = await _eligibility.GetEligibleUsersAsync(guildId);
        if (eligible.Count == 0)
            return (false, "No eligible users in the pool. Add some with `/bowieknife99 add`.", null);

        // Exclude the last bounty target to prevent consecutive repeats
        await using var db = await _dbFactory.CreateDbContextAsync();
        var lastBounty = await db.Bounties
            .Where(b => b.GuildId == guildId)
            .OrderByDescending(b => b.BountyId)
            .FirstOrDefaultAsync();

        var pool = eligible.Where(u => lastBounty is null || u.UserId != lastBounty.TargetUserId).ToList();
        if (pool.Count == 0)
            pool = eligible;

        var chosen = pool[Random.Shared.Next(pool.Count)];

        var bounty = new BountyRecord
        {
            GuildId = guildId,
            TargetUserId = chosen.UserId,
            RolledAt = DateTime.UtcNow,
            Status = "Active",
            ChannelId = channelId
        };

        db.Bounties.Add(bounty);
        await db.SaveChangesAsync();

        return (true, string.Empty, bounty);
    }

    public async Task SetBountyMessageIdAsync(int bountyId, ulong messageId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var bounty = await db.Bounties.FindAsync(bountyId);
        if (bounty is not null)
        {
            bounty.MessageId = messageId;
            await db.SaveChangesAsync();
        }
    }

    public async Task<(ClaimResult Result, string Message)> HandleClaimReactionAsync(
        ulong guildId, ulong reactingUserId, ulong messageId)
    {
        await _lock.WaitAsync();
        try
        {
            var bounty = await GetActiveBountyAsync(guildId);
            if (bounty is null || bounty.MessageId != messageId)
                return (ClaimResult.Ignored, string.Empty);

            if (reactingUserId == bounty.TargetUserId)
                return (ClaimResult.Ignored, string.Empty);

            if (!await _eligibility.IsEligibleAsync(reactingUserId, guildId))
                return (ClaimResult.Ignored, string.Empty);

            if (!_activeClaimsMap.TryGetValue(guildId, out var claim))
            {
                _activeClaimsMap[guildId] = new ClaimAttempt { ClaimerUserId = reactingUserId };
                return (ClaimResult.ClaimInitiated,
                    $"<@{reactingUserId}> is attempting to claim the bounty on <@{bounty.TargetUserId}>! Two more validations needed. React 🎯 to validate!");
            }

            if (reactingUserId == claim.ClaimerUserId)
                return (ClaimResult.Ignored, string.Empty);

            claim.Validators.Add(reactingUserId);

            if (claim.Validators.Count >= 3)
            {
                await _points.AwardPointAsync(claim.ClaimerUserId, guildId);

                await using var db = await _dbFactory.CreateDbContextAsync();
                var dbBounty = await db.Bounties.FindAsync(bounty.BountyId);
                if (dbBounty is not null)
                {
                    dbBounty.Status = "Claimed";
                    dbBounty.ClaimedByUserId = claim.ClaimerUserId;
                    dbBounty.ClaimedAt = DateTime.UtcNow;
                    await db.SaveChangesAsync();
                }

                _activeClaimsMap.Remove(guildId);
                return (ClaimResult.Confirmed,
                    $"✅ <@{claim.ClaimerUserId}> has claimed the bounty on <@{bounty.TargetUserId}>! bowie knife99 is on the move...");
            }

            int remaining = 3 - claim.Validators.Count;
            return (ClaimResult.ValidationAdded, $"Validation added! {remaining} more needed.");
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(bool Handled, string Message)> HandleBlockReactionAsync(
        ulong guildId, ulong reactingUserId, ulong messageId)
    {
        await _lock.WaitAsync();
        try
        {
            var bounty = await GetActiveBountyAsync(guildId);
            if (bounty is null || bounty.MessageId != messageId)
                return (false, string.Empty);

            if (reactingUserId != bounty.TargetUserId)
                return (false, string.Empty);

            if (!_activeClaimsMap.ContainsKey(guildId))
                return (false, string.Empty);

            _activeClaimsMap.Remove(guildId);
            return (true, $"❌ <@{bounty.TargetUserId}> has blocked the claim. The bounty remains open!");
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<List<BountyRecord>> GetHistoryAsync(ulong guildId, int count = 10)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Bounties
            .Where(b => b.GuildId == guildId)
            .OrderByDescending(b => b.BountyId)
            .Take(count)
            .ToListAsync();
    }
}

public enum ClaimResult
{
    Ignored,
    ClaimInitiated,
    ValidationAdded,
    Confirmed
}
