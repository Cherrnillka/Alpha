using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.Services;

public sealed class TagResponderService(
    TagRepository tagRepo,
    SettingsManager settings)
{
    public async Task CheckTagAsync(SocketMessage message)
    {
        if (message.Author.IsBot || message.Channel is not SocketGuildChannel guildChannel)
            return;

        if (!message.Content.StartsWith('.') || message.Content.Length <= 1)
            return;

        string tagName = message.Content[1..].Trim().ToLowerInvariant();
        var tag = await tagRepo.GetAsync(guildChannel.Guild.Id, tagName);
        if (tag is not null && message is SocketUserMessage userMsg)
        {
            var cfg = settings.GetGuildConfig(guildChannel.Guild.Id);
            var container = new ContainerBuilder()
                .WithAccentColor(cfg.GetColorForUser(message.Author.Id))
                .WithTextDisplay(tag.Value);

            await userMsg.ReplyAsync(text: null, components: new ComponentBuilderV2().WithContainer(container).Build());
        }
    }
}
