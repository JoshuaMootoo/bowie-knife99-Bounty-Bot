namespace BowieKnife99BountyBot.Data.Models;

public class UserRecord
{
    public ulong UserId { get; set; }
    public ulong GuildId { get; set; }
    public int Points { get; set; }
    public bool IsEligible { get; set; }
}
