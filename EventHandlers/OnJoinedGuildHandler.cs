using AlphaBot.Configuration;
using AlphaBot.Modules.Development;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.EventHandlers;

public sealed class OnJoinedGuildHandler(
    DiscordSocketClient client,
    InteractionService interactions,
    SettingsManager settings)
{
    public void Register()
    {
        client.JoinedGuild += OnJoinedGuildAsync;
    }

    private async Task OnJoinedGuildAsync(SocketGuild guild)
    {
        var cfg = settings.GetGuildConfig(guild.Id);
        await settings.SaveGuildConfigAsync(guild.Id, cfg);

        var guildModules = interactions.Modules
            .Where(m => m.Name != nameof(DevPanelModule))
            .ToArray();

        await interactions.AddModulesToGuildAsync(guild.Id, deleteMissing: true, guildModules);
        Console.WriteLine($"[Multi-Guild] Бот подключен к серверу '{guild.Name}' ({guild.Id}). Профиль и хабы инициализированы.");
    }
}
