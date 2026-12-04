using AlphaBot.Configuration;
using AlphaBot.Services;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.EventHandlers;

public sealed class OnReactionHandler
{
    private readonly DiscordSocketClient _client;
    private readonly SettingsManager _settings;
    private readonly RpLikesService _rpLikes;

    public OnReactionHandler(DiscordSocketClient client, SettingsManager settings, RpLikesService rpLikes)
    {
        _client = client;
        _settings = settings;
        _rpLikes = rpLikes;
    }

    public void Register()
    {
        _client.ReactionAdded += OnReactionAddedAsync;
        _client.ReactionRemoved += OnReactionRemovedAsync;
    }

    private async Task OnReactionAddedAsync(Cacheable<IUserMessage, ulong> cachedMessage, Cacheable<IMessageChannel, ulong> cachedChannel, SocketReaction reaction)
    {
        await _rpLikes.AddReactionLikeAsync(cachedMessage, cachedChannel, reaction);

        var channel = await cachedChannel.GetOrDownloadAsync() as SocketGuildChannel;
        if (channel is null) return;

        var ids = _settings.GetGuildConfig(channel.Guild.Id).Ids;
        if (ids.ReactionMessage != 0 && reaction.MessageId == ids.ReactionMessage && reaction.Emote.Name != "👍")
        {
            var msg = await cachedMessage.GetOrDownloadAsync();
            if (msg is not null)
            {
                await msg.RemoveReactionAsync(reaction.Emote, reaction.UserId);
            }
        }
    }

    private async Task OnReactionRemovedAsync(Cacheable<IUserMessage, ulong> cachedMessage, Cacheable<IMessageChannel, ulong> cachedChannel, SocketReaction reaction)
    {
        await _rpLikes.RemoveReactionLikeAsync(cachedMessage, cachedChannel, reaction);
    }
}
