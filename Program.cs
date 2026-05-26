using Discord;
using Discord.WebSocket;
using Discord.Interactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using BowieKnife99BountyBot.Data;
using BowieKnife99BountyBot.Services;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((ctx, config) =>
    {
        config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        config.AddEnvironmentVariables();
    })
    .ConfigureServices((ctx, services) =>
    {
        var dbPath = ctx.Configuration["Database:Path"] ?? "bowieknife.db";

        // AddDbContextFactory lets singletons create short-lived contexts on demand
        services.AddDbContextFactory<BotDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}"));

        var socketConfig = new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.Guilds
                           | GatewayIntents.GuildMembers
                           | GatewayIntents.GuildMessageReactions,
            MessageCacheSize = 100
        };

        services.AddSingleton(socketConfig);
        services.AddSingleton<DiscordSocketClient>();
        services.AddSingleton(sp =>
        {
            var client = sp.GetRequiredService<DiscordSocketClient>();
            return new InteractionService(client, new InteractionServiceConfig
            {
                DefaultRunMode = RunMode.Async
            });
        });

        services.AddSingleton<EligibilityService>();
        services.AddSingleton<PointsService>();
        services.AddSingleton<BountyService>();
        services.AddSingleton<ReactionHandlerService>();

        services.AddHostedService<BotService>();
    })
    .Build();

await host.RunAsync();
