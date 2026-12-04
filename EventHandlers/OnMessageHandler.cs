using AlphaBot.Configuration;
using AlphaBot.Services;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.EventHandlers;

public sealed class OnMessageHandler(
    DiscordSocketClient client,
    SettingsManager settings,
    StaffPingService staffPing,
    TagResponderService tagResponder,
    RpRatingService rpRating,
    KeyWordsService keyWords,
    NrpEconomyService nrpEconomy)
{
    public void Register()
    {
        client.MessageReceived += OnMessageReceivedAsync;
        client.MessageDeleted += OnMessageDeletedAsync;
        client.MessageUpdated += OnMessageUpdatedAsync;
    }

    private async Task OnMessageReceivedAsync(SocketMessage message)
    {
        if (message.Author.IsBot) return;

        if (message.Channel is not SocketGuildChannel guildChan) return;

        ulong guildId = guildChan.Guild.Id;
        var guildCfg = settings.GetGuildConfig(guildId);

        await staffPing.ProcessPingAsync(message);
        await tagResponder.CheckTagAsync(message);
        await rpRating.ChangeXpAsync(message, message.Content.Length, 1);
        await keyWords.AddWordAsync(message);
        await keyWords.CheckWordAsync(message);

        if (message.Content.StartsWith("qwe"))
        {
            ulong staffRoleId = guildCfg.Roles.Staff;
            ulong devGuildId = guildCfg.StaffServer.GuildId;
            var guildUser = message.Author as SocketGuildUser;

            bool isStaff = (staffRoleId != 0 && guildUser?.Roles.Any(r => r.Id == staffRoleId) == true) ||
                           guildUser?.GuildPermissions.Administrator == true;
            if (isStaff || (devGuildId != 0 && guildId == devGuildId))
            {
                string textToSend = message.Content[3..];
                try { await message.DeleteAsync(); } catch { /* Ignore */ }
                if (!string.IsNullOrWhiteSpace(textToSend))
                {
                    var qweContainer = new ContainerBuilder().WithAccentColor(guildCfg.MainColor).WithTextDisplay(textToSend.Trim());
                    await message.Channel.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(qweContainer).Build());
                }
            }
        }

        await nrpEconomy.ChangeMoneyForMessageAsync(guildId, message.Content.Length, message.Author.Id, 1);
    }

    private async Task OnMessageDeletedAsync(Cacheable<IMessage, ulong> cachedMessage, Cacheable<IMessageChannel, ulong> cachedChannel)
    {
        if (!cachedMessage.HasValue) return;
        var message = cachedMessage.Value;
        if (message.Author.IsBot || message.Channel is not SocketGuildChannel guildChan) return;

        ulong guildId = guildChan.Guild.Id;
        await keyWords.RemoveWordAsync(message);
        await nrpEconomy.ChangeMoneyForMessageAsync(guildId, message.Content.Length, message.Author.Id, -1);
        await rpRating.ChangeXpAsync(message, message.Content.Length, -1);
    }

    private async Task OnMessageUpdatedAsync(Cacheable<IMessage, ulong> beforeCache, SocketMessage after, ISocketMessageChannel channel)
    {
        if (!beforeCache.HasValue || after.Author.IsBot || channel is not SocketGuildChannel guildChan) return;
        var before = beforeCache.Value;

        int diff = before.Content.Length - after.Content.Length;
        if (diff != 0)
        {
            await nrpEconomy.ChangeMoneyForMessageAsync(guildChan.Guild.Id, diff, after.Author.Id, -1);
            await rpRating.ChangeXpAsync(after, diff, -1);
        }
    }
}
