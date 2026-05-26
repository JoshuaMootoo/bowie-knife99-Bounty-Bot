using Microsoft.EntityFrameworkCore;
using BowieKnife99BountyBot.Data.Models;

namespace BowieKnife99BountyBot.Data;

public class BotDbContext : DbContext
{
    public DbSet<UserRecord> Users { get; set; }
    public DbSet<BountyRecord> Bounties { get; set; }

    public BotDbContext(DbContextOptions<BotDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRecord>()
            .HasKey(u => new { u.UserId, u.GuildId });

        modelBuilder.Entity<BountyRecord>()
            .HasKey(b => b.BountyId);

        modelBuilder.Entity<BountyRecord>()
            .Property(b => b.BountyId)
            .ValueGeneratedOnAdd();
    }
}
