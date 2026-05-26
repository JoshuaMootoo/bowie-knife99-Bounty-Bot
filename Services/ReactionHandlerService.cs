using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;

namespace BowieKnife99BountyBot.Services;

public class ReactionHandlerService
{
    private readonly DiscordSocketClient _client;
    private readonly BountyService _bounty;
    private readonly ILogger<ReactionHandlerService> _logger;

    public ReactionHandlerService(DiscordSocketClient client, BountyService bounty, ILogger<ReactionHandlerService> logger)
    {
        _client = client;
        _bounty = bounty;
        _logger = logger;
    }

    public void Register()
    {
        _client.ReactionAdded += OnReactionAddedAsync;
    }

    private async Task OnReactionAddedAsync(
        Cacheable<IUserMessage, ulong> cachedMessage,
        Cacheable<IMessageChannel, ulong> cachedChannel,
        SocketReaction reaction)
    {
        if (reaction.UserId == _client.CurrentUser.Id)
            return;

        var channel = await cachedChannel.GetOrDownloadAsync();
        if (channel is not SocketGuildChannel guildChannel)
            return;

        ulong guildId = guildChannel.Guild.Id;
        ulong messageId = cachedMessage.Id;
        ulong userId = reaction.UserId;
        string emote = reaction.Emote.Name;

        try
        {
            if (emote == "🎯")
            {
                var (_, message) = await _bounty.HandleClaimReactionAsync(guildId, userId, messageId);
                if (!string.IsNullOrEmpty(message))
                    await channel.SendMessageAsync(message);
            }
            else if (emote == "❌")
            {
                var (handled, message) = await _bounty.HandleBlockReactionAsync(guildId, userId, messageId);
                if (handled && !string.IsNullOrEmpty(message))
                    await channel.SendMessageAsync(message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling reaction from user {UserId} on message {MessageId}", userId, messageId);
        }
    }
}
