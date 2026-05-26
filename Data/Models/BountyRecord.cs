namespace BowieKnife99BountyBot.Data.Models;

public class BountyRecord
{
    public int BountyId { get; set; }
    public ulong GuildId { get; set; }
    public ulong TargetUserId { get; set; }
    public DateTime RolledAt { get; set; }
    public ulong? ClaimedByUserId { get; set; }
    public DateTime? ClaimedAt { get; set; }
    public ulong MessageId { get; set; }
    public ulong ChannelId { get; set; }
    public string Status { get; set; } = "Active";
}
