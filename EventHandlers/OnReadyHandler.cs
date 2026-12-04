using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;
using AlphaBot.Modules.Development;
using AlphaBot.Services;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.EventHandlers;

public sealed class OnReadyHandler(
    DiscordSocketClient client,
    InteractionService interactions,
    SettingsManager settings,
    NrpRepository nrpRepo,
    TicketService ticketService,
    PeriodicCycleService periodicCycle)
{
    public const ulong RootDeveloperId = 1028041181478780948;

    public void Register()
    {
        client.Ready += OnReadyAsync;
    }

    private async Task OnReadyAsync()
    {
        await client.SetStatusAsync(UserStatus.Online);
        await client.SetGameAsync("/гайд | /меню", type: ActivityType.Watching);

        if (!settings.Global.GlobalDevelopers.Contains(RootDeveloperId))
        {
            settings.Global.GlobalDevelopers.Add(RootDeveloperId);
            await settings.SaveGlobalSettingsFileAsync();
        }

        string today = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");
        await nrpRepo.ResetActiveStreaksDateOnStartupAsync(today);

        // Серверные модули (без DevPanelModule) регистрируем только на уровне серверов
        var guildModules = interactions.Modules
            .Where(m => m.Name != nameof(DevPanelModule))
            .ToArray();

        foreach (var guild in client.Guilds)
        {
            var cfg = settings.GetGuildConfig(guild.Id);
            await settings.SaveGuildConfigAsync(guild.Id, cfg);
            await interactions.AddModulesToGuildAsync(guild.Id, deleteMissing: true, guildModules);
        }

        // Глобально регистрируем ТОЛЬКО DevPanelModule (/дев), одновременно удаляя старые глобальные дубликаты
        var devModules = interactions.Modules
            .Where(m => m.Name == nameof(DevPanelModule))
            .ToArray();

        await interactions.AddModulesGloballyAsync(deleteMissing: true, devModules);

        Console.WriteLine($"{client.CurrentUser} жив! Подключено серверов: {client.Guilds.Count}. Команды синхронизированы без дубликатов.");

        await ticketService.LoadAllGuildTicketsAsync();
        periodicCycle.Start();
    }
}
