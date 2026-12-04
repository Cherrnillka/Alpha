using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.Services;

public sealed class StaffStatisticService
{
    private readonly DiscordSocketClient _client;
    private readonly CharacterRepository _characterRepo;
    private readonly SettingsManager _settings;

    public StaffStatisticService(DiscordSocketClient client, CharacterRepository characterRepo, SettingsManager settings)
    {
        _client = client;
        _characterRepo = characterRepo;
        _settings = settings;
    }

    public async Task UpdateAllGuildsAnketsStatisticsAsync()
    {
        foreach (var guild in _client.Guilds)
        {
            try
            {
                await UpdateGuildAnketsStatisticsAsync(guild.Id);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[StaffStatisticService] Ошибка обновления статистики на сервере {guild.Id}: {ex.Message}");
            }
        }
    }

    public async Task UpdateGuildAnketsStatisticsAsync(ulong guildId)
    {
        var guildCfg = _settings.GetGuildConfig(guildId);
        ulong statsChannelId = guildCfg.Ids.StaffStatisticsChannel;
        if (statsChannelId == 0) return;

        if (_client.GetChannel(statsChannelId) is not SocketTextChannel channel)
            return;

        var anketologIds = await _characterRepo.GetAllAnketologsAsync(guildId);
        var counts = anketologIds
            .GroupBy(id => id)
            .Select(g => (UserId: g.Key, Count: g.Count()))
            .OrderByDescending(x => x.Count)
            .ToList();

        var lines = new List<string>();
        foreach (var (userId, count) in counts)
        {
            var user = _client.GetUser(userId);
            if (user is null) continue;
            lines.Add($"• **`{user.Username}`** — `{count}` анкет");
        }

        string description = lines.Count > 0
            ? string.Join("\n", lines)
            : "• Пока нет проверенных анкет.";

        var container = new ContainerBuilder()
            .WithAccentColor(guildCfg.MainColor)
            .WithTextDisplay($"## 📊 Статистика проверенных анкет\n{description}");

        var components = new ComponentBuilderV2().WithContainer(container).Build();

        var existingMessages = await channel.GetMessagesAsync(limit: 100).FlattenAsync();
        foreach (var msg in existingMessages)
        {
            try { await msg.DeleteAsync(); } catch { /* Ignore */ }
        }

        await channel.SendMessageAsync(components: components);
    }
}
