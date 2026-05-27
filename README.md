# bowie knife99 Bounty Bot

A Discord bot themed around the Forza Horizon drivatar bowie knife99. Randomly selects a server member as a bounty target, with a community-driven claim and validation system powered by reactions.

---

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A Discord bot application and token ([Discord Developer Portal](https://discord.com/developers/applications))
- SQLite (bundled via NuGet — no separate install needed)

---

## Discord Bot Setup

1. Go to the [Discord Developer Portal](https://discord.com/developers/applications) and create a new application.
2. Under **Bot**, create a bot user and copy the token.
3. Under **Bot**, enable the following **Privileged Gateway Intents**:
   - **Server Members Intent** (required for `/addall` and member lookups)
   - **Message Content Intent** is not needed
4. Under **OAuth2 → URL Generator**, select the `bot` and `applications.commands` scopes, then choose the following bot permissions:
   - Send Messages
   - Embed Links
   - Add Reactions
   - Read Message History
5. Use the generated URL to invite the bot to your server.

---

## Configuration

### 1. Set the bot token

Store the bot token as an environment variable — **never hardcode it**.

**Linux / Raspberry Pi:**
```bash
export BOWIE_BOT_TOKEN=your_token_here
```

To make it permanent, add it to `/etc/environment` or the systemd service file (see [Deployment](#deployment--raspberry-pi-5)).

**Windows:**
```powershell
$env:BOWIE_BOT_TOKEN = "your_token_here"
```

### 2. Set the role ID (for role-gated commands)

Edit `appsettings.json` and fill in the `RollRoleId` with the Discord role ID that should have access to admin commands (roll, add, remove, clear, etc.):

```json
{
  "Discord": {
    "Token": "",
    "RollRoleId": "123456789012345678"
  },
  "Database": {
    "Path": "/home/pi/bowieknifebot/data/bowieknife.db"
  }
}
```

To find a role ID in Discord: go to **Server Settings → Roles**, right-click the role and select **Copy Role ID** (requires Developer Mode to be enabled in Discord settings).

The `Token` field in `appsettings.json` can be left blank — the bot reads from the `BOWIE_BOT_TOKEN` environment variable first.

---

## Running Locally

```bash
# Clone the repo
git clone https://github.com/joshuamootoo/bowie-knife99-bounty-bot.git
cd bowie-knife99-bounty-bot

# Install dependencies
dotnet restore

# Create the database (first run only)
dotnet ef migrations add Initial
dotnet ef database update

# Run the bot
BOWIE_BOT_TOKEN=your_token_here dotnet run
```

---

## Deployment — Raspberry Pi 5

### 1. Install .NET 8 on the Pi

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh | bash /dev/stdin --channel 8.0 --runtime dotnet
echo 'export PATH=$PATH:$HOME/.dotnet' >> ~/.bashrc
source ~/.bashrc
```

### 2. Publish and copy the bot

On your development machine:

```bash
dotnet publish -c Release -r linux-arm64 --self-contained false -o ./publish
scp -r ./publish pi@<pi-ip>:/home/pi/bowieknifebot
```

### 3. Create the database directory

On the Pi:

```bash
mkdir -p /home/pi/bowieknifebot/data
```

### 4. Set up the systemd service

Copy the service file and configure it:

```bash
sudo cp /home/pi/bowieknifebot/systemd/bowieknife99.service /etc/systemd/system/bowieknife99.service
```

Edit the service file to set your token:

```bash
sudo nano /etc/systemd/system/bowieknife99.service
```

Replace `your_token_here` in the `Environment=` line with your actual bot token.

Enable and start the service:

```bash
sudo systemctl daemon-reload
sudo systemctl enable bowieknife99
sudo systemctl start bowieknife99
sudo systemctl status bowieknife99
```

View logs:

```bash
journalctl -u bowieknife99 -f
```

---

## Commands

All commands are in the `/bowieknife99` slash command group.

| Command | Description | Role-gated |
|---------|-------------|------------|
| `/bowieknife99 roll` | Roll a new bounty target | Yes |
| `/bowieknife99 add @user` | Add a user to the eligible pool | Yes |
| `/bowieknife99 addall` | Add all non-bot server members to the pool | Yes |
| `/bowieknife99 remove @user` | Remove a user from the eligible pool | Yes |
| `/bowieknife99 list` | Show all eligible users | No |
| `/bowieknife99 clear` | Clear the entire eligible pool | Yes |
| `/bowieknife99 status` | Show the currently active bounty target | No |
| `/bowieknife99 leaderboard` | Show top claimers by points | No |
| `/bowieknife99 history` | Show past bounties and who claimed them | No |
| `/bowieknife99 stats @user` | Show individual user stats | No |
| `/bowieknife99 help` | Show all commands | No |

Role-gated commands require the role configured in `RollRoleId`.

---

## How the Bounty System Works

1. A user with the configured role runs `/bowieknife99 roll` — the bot picks a random eligible member and posts a WANTED embed.
2. Any eligible pool member (not the target) reacts 🎯 to initiate a claim attempt.
3. Two other eligible members react 🎯 to validate the claim (3 validations total, not counting the claimer).
4. Once confirmed, the claimer earns +1 point and the bounty is marked claimed.
5. The target can react ❌ to block the active claim attempt and reset it.
