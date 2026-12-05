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

        var counts = await _characterRepo.GetAnketologStatisticsAsync(guildId);

        var lines = new List<string>(counts.Count);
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

        var existingMessages = (await channel.GetMessagesAsync(limit: 50).FlattenAsync()).ToList();

        // Если в канале ровно одно сообщение от самого бота, обновляем его на месте без удаления
        if (existingMessages.Count == 1 &&
            existingMessages[0].Author.Id == _client.CurrentUser.Id &&
            existingMessages[0] is IUserMessage singleBotMsg)
        {
            try
            {
                await singleBotMsg.ModifyAsync(m =>
                {
                    m.Components = components;
                    m.Embed = null;
                });
                return;
            }
            catch
            {
                // Если редактирование не удалось, пересоздадим ниже
            }
        }

        if (existingMessages.Count > 0)
        {
            var cutoff = DateTimeOffset.UtcNow.AddDays(-14);
            var bulkDeletable = existingMessages.Where(m => m.Timestamp > cutoff).ToList();
            var olderMessages = existingMessages.Where(m => m.Timestamp <= cutoff).ToList();

            if (bulkDeletable.Count > 1)
            {
                try { await channel.DeleteMessagesAsync(bulkDeletable); } catch { /* Ignore */ }
            }
            else if (bulkDeletable.Count == 1)
            {
                try { await bulkDeletable[0].DeleteAsync(); } catch { /* Ignore */ }
            }

            foreach (var msg in olderMessages)
            {
                try { await msg.DeleteAsync(); } catch { /* Ignore */ }
            }
        }

        await channel.SendMessageAsync(components: components);
    }
}
