using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Configuration;
using BowieKnife99BountyBot.Services;

namespace BowieKnife99BountyBot.Modules;

[Group("bowieknife99", "bowie knife99 Bounty Bot commands")]
public class BountyModule : InteractionModuleBase<SocketInteractionContext>
{
    private readonly BountyService _bounty;
    private readonly EligibilityService _eligibility;
    private readonly PointsService _points;
    private readonly IConfiguration _configuration;

    public BountyModule(
        BountyService bounty,
        EligibilityService eligibility,
        PointsService points,
        IConfiguration configuration)
    {
        _bounty = bounty;
        _eligibility = eligibility;
        _points = points;
        _configuration = configuration;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private bool HasRollRole()
    {
        if (!ulong.TryParse(_configuration["Discord:RollRoleId"], out var roleId))
            return false;

        var guildUser = Context.User as SocketGuildUser;
        return guildUser?.Roles.Any(r => r.Id == roleId) ?? false;
    }

    private async Task DenyAsync()
    {
        await RespondAsync("🚫 You don't have permission to use this command.", ephemeral: true);
    }

    // ── Roll ─────────────────────────────────────────────────────────────────

    [SlashCommand("roll", "Roll a new bounty target")]
    public async Task RollAsync()
    {
        if (!HasRollRole()) { await DenyAsync(); return; }

        await DeferAsync();

        var (success, errorMsg, bountyRecord) = await _bounty.RollBountyAsync(
            Context.Guild.Id, Context.Channel.Id);

        if (!success)
        {
            await FollowupAsync(errorMsg);
            return;
        }

        var embed = new EmbedBuilder()
            .WithTitle("WANTED")
            .WithDescription($"🎯 bowie knife99 has chosen <@{bountyRecord!.TargetUserId}> as the next target.")
            .WithColor(new Color(0xD4, 0x0, 0x0))
            .WithFooter("React 🎯 to claim • React ❌ to block (target only)")
            .WithTimestamp(DateTimeOffset.UtcNow)
            .Build();

        var msg = await FollowupAsync(embed: embed);

        // Seed reactions
        await msg.AddReactionAsync(new Emoji("🎯"));
        await msg.AddReactionAsync(new Emoji("❌"));

        // Persist the message ID so reaction handler can match it
        await _bounty.SetBountyMessageIdAsync(bountyRecord.BountyId, msg.Id);
    }

    // ── Add ──────────────────────────────────────────────────────────────────

    [SlashCommand("add", "Add a user to the eligible pool")]
    public async Task AddAsync(
        [Summary("user", "The user to add")] SocketGuildUser user)
    {
        if (!HasRollRole()) { await DenyAsync(); return; }

        if (user.IsBot)
        {
            await RespondAsync("Bots cannot be added to the eligible pool.", ephemeral: true);
            return;
        }

        await _eligibility.AddUserAsync(user.Id, Context.Guild.Id);
        await RespondAsync($"✅ <@{user.Id}> added to the eligible pool.");
    }

    // ── Add All ───────────────────────────────────────────────────────────────

    [SlashCommand("addall", "Add all non-bot server members to the eligible pool")]
    public async Task AddAllAsync()
    {
        if (!HasRollRole()) { await DenyAsync(); return; }

        await DeferAsync();

        var guild = Context.Guild;
        await guild.DownloadUsersAsync();

        int count = 0;
        foreach (var member in guild.Users.Where(u => !u.IsBot))
        {
            await _eligibility.AddUserAsync(member.Id, guild.Id);
            count++;
        }

        await FollowupAsync($"✅ Added {count} members to the eligible pool.");
    }

    // ── Remove ───────────────────────────────────────────────────────────────

    [SlashCommand("remove", "Remove a user from the eligible pool")]
    public async Task RemoveAsync(
        [Summary("user", "The user to remove")] SocketGuildUser user)
    {
        if (!HasRollRole()) { await DenyAsync(); return; }

        await _eligibility.RemoveUserAsync(user.Id, Context.Guild.Id);
        await RespondAsync($"✅ <@{user.Id}> removed from the eligible pool.");
    }

    // ── List ─────────────────────────────────────────────────────────────────

    [SlashCommand("list", "Show all eligible users")]
    public async Task ListAsync()
    {
        var users = await _eligibility.GetEligibleUsersAsync(Context.Guild.Id);

        if (users.Count == 0)
        {
            await RespondAsync("The eligible pool is empty.");
            return;
        }

        var mentions = string.Join("\n", users.Select(u => $"• <@{u.UserId}>"));

        var embed = new EmbedBuilder()
            .WithTitle("Eligible Pool")
            .WithDescription(mentions)
            .WithColor(Color.Gold)
            .Build();

        await RespondAsync(embed: embed);
    }

    // ── Clear ─────────────────────────────────────────────────────────────────

    [SlashCommand("clear", "Clear the entire eligible pool")]
    public async Task ClearAsync()
    {
        if (!HasRollRole()) { await DenyAsync(); return; }

        await _eligibility.ClearPoolAsync(Context.Guild.Id);
        await RespondAsync("✅ Eligible pool cleared.");
    }

    // ── Status ────────────────────────────────────────────────────────────────

    [SlashCommand("status", "Show the currently active bounty target")]
    public async Task StatusAsync()
    {
        var active = await _bounty.GetActiveBountyAsync(Context.Guild.Id);

        if (active is null)
        {
            await RespondAsync("No active bounty right now. Roll one with `/bowieknife99 roll`!");
            return;
        }

        var embed = new EmbedBuilder()
            .WithTitle("Active Bounty")
            .WithDescription($"🎯 <@{active.TargetUserId}> is the current target.")
            .WithColor(Color.Red)
            .WithFooter($"Rolled at {active.RolledAt:yyyy-MM-dd HH:mm} UTC")
            .Build();

        await RespondAsync(embed: embed);
    }

    // ── Leaderboard ───────────────────────────────────────────────────────────

    [SlashCommand("leaderboard", "Show top claimers by points")]
    public async Task LeaderboardAsync()
    {
        var top = await _points.GetLeaderboardAsync(Context.Guild.Id);

        if (top.Count == 0)
        {
            await RespondAsync("No points have been awarded yet.");
            return;
        }

        var lines = top.Select((u, i) => $"**#{i + 1}** <@{u.UserId}> — {u.Points} pt{(u.Points == 1 ? "" : "s")}");

        var embed = new EmbedBuilder()
            .WithTitle("Bounty Leaderboard")
            .WithDescription(string.Join("\n", lines))
            .WithColor(Color.Gold)
            .Build();

        await RespondAsync(embed: embed);
    }

    // ── History ───────────────────────────────────────────────────────────────

    [SlashCommand("history", "Show past bounties and who claimed them")]
    public async Task HistoryAsync()
    {
        var history = await _bounty.GetHistoryAsync(Context.Guild.Id);

        if (history.Count == 0)
        {
            await RespondAsync("No bounty history yet.");
            return;
        }

        var lines = history.Select(b =>
        {
            var date = b.RolledAt.ToString("yyyy-MM-dd");
            var claimed = b.ClaimedByUserId.HasValue
                ? $"claimed by <@{b.ClaimedByUserId}>"
                : "unclaimed";
            return $"• <@{b.TargetUserId}> ({date}) — {claimed}";
        });

        var embed = new EmbedBuilder()
            .WithTitle("Bounty History")
            .WithDescription(string.Join("\n", lines))
            .WithColor(Color.DarkGrey)
            .Build();

        await RespondAsync(embed: embed);
    }

    // ── Stats ─────────────────────────────────────────────────────────────────

    [SlashCommand("stats", "Show individual user stats")]
    public async Task StatsAsync(
        [Summary("user", "The user to look up")] SocketGuildUser user)
    {
        var record = await _points.GetUserStatsAsync(user.Id, Context.Guild.Id);

        int points = record?.Points ?? 0;
        bool eligible = record?.IsEligible ?? false;

        var embed = new EmbedBuilder()
            .WithTitle($"Stats for {user.DisplayName}")
            .AddField("Points", points, true)
            .AddField("In Pool", eligible ? "Yes" : "No", true)
            .WithColor(Color.Blue)
            .Build();

        await RespondAsync(embed: embed);
    }

    // ── Help ──────────────────────────────────────────────────────────────────

    [SlashCommand("help", "Show all available commands with descriptions")]
    public async Task HelpAsync()
    {
        var embed = new EmbedBuilder()
            .WithTitle("bowie knife99 Bounty Bot — Commands")
            .WithColor(Color.Gold)
            .WithDescription(
                "`/bowieknife99 roll` — Roll a new bounty target *(role-gated)*\n" +
                "`/bowieknife99 add @user` — Add a user to the eligible pool *(role-gated)*\n" +
                "`/bowieknife99 addall` — Add all non-bot server members *(role-gated)*\n" +
                "`/bowieknife99 remove @user` — Remove a user from the pool *(role-gated)*\n" +
                "`/bowieknife99 list` — Show eligible users\n" +
                "`/bowieknife99 clear` — Clear the eligible pool *(role-gated)*\n" +
                "`/bowieknife99 status` — Show the active bounty target\n" +
                "`/bowieknife99 leaderboard` — Top claimers by points\n" +
                "`/bowieknife99 history` — Past bounties and who claimed them\n" +
                "`/bowieknife99 stats @user` — Individual user stats\n" +
                "`/bowieknife99 help` — Show this message\n\n" +
                "Commands marked *(role-gated)* require the configured server role.")
            .Build();

        await RespondAsync(embed: embed);
    }
}
