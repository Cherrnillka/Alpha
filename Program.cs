using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;
using AlphaBot.EventHandlers;
using AlphaBot.Services;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace AlphaBot;

public sealed class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--import-legacy")
        {
            try
            {
                var imported = LegacySettingsImporter.ImportFromLegacyFolder(args[1]);
                var manager = new SettingsManager();
                await manager.SaveGlobalSettingsFileAsync(imported);
                Console.WriteLine("Создан мультисерверный Resources/CONFIG.json на базе старого бота.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Не удалось перенести настройки ({ex.GetType().Name}): {ex.Message}");
                return 1;
            }
        }

        string? token = Environment.GetEnvironmentVariable("DISCORD_TOKEN");
        if (string.IsNullOrWhiteSpace(token))
        {
            Console.Error.WriteLine("Для запуска задайте переменную окружения DISCORD_TOKEN.");
            return 1;
        }

        var settingsManager = new SettingsManager();
        var globalSettings = settingsManager.LoadGlobalSettings();

        var connectionFactory = new SqliteConnectionFactory();
        await connectionFactory.InitializeDatabaseAsync(globalSettings.DefaultGuildTemplate.GuildId);

        var guildSettingsRepo = new GuildSettingsRepository(connectionFactory);
        settingsManager.AttachRepository(guildSettingsRepo);
        await settingsManager.InitializeGuildConfigsFromDbAsync();

        var socketConfig = new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.All
                & ~GatewayIntents.GuildPresences
                & ~GatewayIntents.GuildScheduledEvents
                & ~GatewayIntents.GuildInvites,
            AlwaysDownloadUsers = true,
            MessageCacheSize = 200,
            LogLevel = LogSeverity.Info
        };

        var interactionConfig = new InteractionServiceConfig
        {
            DefaultRunMode = RunMode.Async,
            LogLevel = LogSeverity.Info
        };

        using var services = new ServiceCollection()
            .AddSingleton(settingsManager)
            .AddSingleton(connectionFactory)
            .AddSingleton(guildSettingsRepo)
            // Репозитории БД (все с поддержкой guild_id)
            .AddSingleton<NrpRepository>()
            .AddSingleton<ClanRepository>()
            .AddSingleton<ModerationRepository>()
            .AddSingleton<CharacterRepository>()
            .AddSingleton<RpEconomyRepository>()
            .AddSingleton<InventoryRepository>()
            .AddSingleton<RpProgressRepository>()
            .AddSingleton<TagRepository>()
            .AddSingleton<AchievementRepository>()
            .AddSingleton<StaffRepository>()
            .AddSingleton<TicketRepository>()
            .AddSingleton<DeveloperQueryRepository>()
            // Discord.Net клиенты
            .AddSingleton(new DiscordSocketClient(socketConfig))
            .AddSingleton(sp => new InteractionService(sp.GetRequiredService<DiscordSocketClient>(), interactionConfig))
            // Мультисерверные сервисы бизнес-логики
            .AddSingleton<LoggingService>()
            .AddSingleton<NrpEconomyService>()
            .AddSingleton<RpRatingService>()
            .AddSingleton<RpLikesService>()
            .AddSingleton<BannerService>()
            .AddSingleton<StaffStatisticService>()
            .AddSingleton<PeriodicCycleService>()
            .AddSingleton<TicketService>()
            .AddSingleton<ForumApplicationService>()
            .AddSingleton<StaffPingService>()
            .AddSingleton<TagResponderService>()
            .AddSingleton<KeyWordsService>()
            // Обработчики событий
            .AddSingleton<OnMessageHandler>()
            .AddSingleton<OnReactionHandler>()
            .AddSingleton<OnRoleHandler>()
            .AddSingleton<OnJoinedGuildHandler>()
            .AddSingleton<OnForumPostHandler>()
            .AddSingleton<OnReadyHandler>()
            .AddSingleton<InteractionCreatedHandler>()
            .BuildServiceProvider();

        var client = services.GetRequiredService<DiscordSocketClient>();
        var interactions = services.GetRequiredService<InteractionService>();

        client.Log += LogAsync;
        interactions.Log += LogAsync;

        await interactions.AddModulesAsync(typeof(Program).Assembly, services);

        services.GetRequiredService<OnMessageHandler>().Register();
        services.GetRequiredService<OnReactionHandler>().Register();
        services.GetRequiredService<OnRoleHandler>().Register();
        services.GetRequiredService<OnJoinedGuildHandler>().Register();
        services.GetRequiredService<OnForumPostHandler>().Register();
        services.GetRequiredService<OnReadyHandler>().Register();
        services.GetRequiredService<InteractionCreatedHandler>().Register();

        await client.LoginAsync(TokenType.Bot, token);
        await client.StartAsync();

        await Task.Delay(Timeout.Infinite);
        return 0;
    }

    private static Task LogAsync(LogMessage log)
    {
        if (log.Message is not null && log.Message.Contains("THREAD_MEMBERS_UPDATE"))
            return Task.CompletedTask;

        Console.WriteLine(log.ToString());
        return Task.CompletedTask;
    }
}
