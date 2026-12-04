using System.Collections.Concurrent;
using AlphaBot.Configuration;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.Services;

public sealed class KeyWordsService
{
    private readonly DiscordSocketClient _client;
    private readonly SettingsManager _settings;
    private readonly ConcurrentDictionary<ulong, ConcurrentDictionary<string, string>> _wordsByGuild = new();
    private readonly ConcurrentDictionary<ulong, bool> _loadedByGuild = new();

    public KeyWordsService(DiscordSocketClient client, SettingsManager settings)
    {
        _client = client;
        _settings = settings;
    }

    private ConcurrentDictionary<string, string> GetGuildWords(ulong guildId) =>
        _wordsByGuild.GetOrAdd(guildId, _ => new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase));

    private void ParseAndStoreLine(ulong guildId, string content)
    {
        int colonIdx = content.IndexOf(':');
        if (colonIdx <= 0) return;

        string keysPart = content[..colonIdx].ToLowerInvariant();
        string valuePart = content[(colonIdx + 1)..];
        var dict = GetGuildWords(guildId);

        foreach (string key in keysPart.Split(", ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            dict[key] = valuePart;
        }
    }

    public async Task AddWordAsync(SocketMessage message)
    {
        if (message.Channel is not SocketGuildChannel guildChannel) return;
        ulong guildId = guildChannel.Guild.Id;
        var guildCfg = _settings.GetGuildConfig(guildId);

        ulong sourceChannelId = guildCfg.Ids.KeywordSourceChannel;
        if (sourceChannelId == 0 || message.Channel.Id != sourceChannelId) return;

        if (!message.Content.Contains(':'))
        {
            try { await message.DeleteAsync(); } catch { /* Ignore */ }
            return;
        }

        ParseAndStoreLine(guildId, message.Content);
        await message.AddReactionAsync(new Emoji("✅"));
    }

    public Task RemoveWordAsync(IMessage message)
    {
        if (message.Channel is not SocketGuildChannel guildChannel) return Task.CompletedTask;
        ulong guildId = guildChannel.Guild.Id;
        var guildCfg = _settings.GetGuildConfig(guildId);

        ulong sourceChannelId = guildCfg.Ids.KeywordSourceChannel;
        if (sourceChannelId == 0 || message.Channel.Id != sourceChannelId) return Task.CompletedTask;

        int colonIdx = message.Content.IndexOf(':');
        if (colonIdx > 0)
        {
            string key = message.Content[..colonIdx].ToLowerInvariant();
            GetGuildWords(guildId).TryRemove(key, out _);
        }
        return Task.CompletedTask;
    }

    public async Task CheckWordAsync(SocketMessage message)
    {
        if (message.Author.IsBot || message.Channel is not SocketGuildChannel guildChannel) return;
        ulong guildId = guildChannel.Guild.Id;
        var guildCfg = _settings.GetGuildConfig(guildId);

        ulong gameChannelId = guildCfg.Ids.KeywordGameChannel;
        ulong sourceChannelId = guildCfg.Ids.KeywordSourceChannel;
        if (gameChannelId == 0 || message.Channel.Id != gameChannelId) return;

        if (!_loadedByGuild.GetValueOrDefault(guildId) && sourceChannelId != 0 && _client.GetChannel(sourceChannelId) is IMessageChannel srcChannel)
        {
            var history = await srcChannel.GetMessagesAsync(limit: 500).FlattenAsync();
            foreach (var msg in history)
            {
                ParseAndStoreLine(guildId, msg.Content);
            }
            _loadedByGuild[guildId] = true;
        }

        string lookup = message.Content.Trim().ToLowerInvariant();
        if (GetGuildWords(guildId).TryGetValue(lookup, out string? response) && message is SocketUserMessage userMsg)
        {
            var kwContainer = new ContainerBuilder().WithAccentColor(guildCfg.MainColor).WithTextDisplay(response);
            await userMsg.ReplyAsync(text: null, components: new ComponentBuilderV2().WithContainer(kwContainer).Build());
        }
        else
        {
            try { await message.DeleteAsync(); } catch { /* Ignore */ }
        }
    }
}
