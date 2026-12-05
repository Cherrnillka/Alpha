using System.Collections.Concurrent;
using AlphaBot.Data.Repositories;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.Services;

public sealed class RpLikesService
{
    private readonly DiscordSocketClient _client;
    private readonly RpProgressRepository _progressRepo;
    private readonly RpRatingService _rpRating;
    private readonly ConcurrentDictionary<(ulong GuildId, ulong UserId), DateTimeOffset> _cooldowns = new();

    public RpLikesService(DiscordSocketClient client, RpProgressRepository progressRepo, RpRatingService rpRating)
    {
        _client = client;
        _progressRepo = progressRepo;
        _rpRating = rpRating;
    }

    private async Task<bool> CheckCooldownAsync(ulong guildId, IUser user, IMessageChannel channel, IUserMessage message, IEmote emote)
    {
        var now = DateTimeOffset.UtcNow;
        var key = (guildId, user.Id);
        if (_cooldowns.TryGetValue(key, out var lastUsed))
        {
            var nextAllowed = lastUsed.AddMinutes(30);
            if (nextAllowed > now)
            {
                int remainingMinutes = (int)Math.Ceiling((nextAllowed - now).TotalMinutes);
                var warnContainer = new ContainerBuilder().WithAccentColor(Color.Orange).WithTextDisplay($"⏳ {user.Mention}, вы не можете ставить оценку ещё **{remainingMinutes}** мин.!");
                var warningMsg = await channel.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(warnContainer).Build());
                _ = Task.Run(async () =>
                {
                    await Task.Delay(TimeSpan.FromSeconds(5));
                    try { await warningMsg.DeleteAsync(); } catch { /* Ignore */ }
                });

                try { await message.RemoveReactionAsync(emote, user); } catch { /* Ignore */ }
                return false;
            }
        }

        return true;
    }

    public async Task AddReactionLikeAsync(Cacheable<IUserMessage, ulong> cachedMessage, Cacheable<IMessageChannel, ulong> cachedChannel, SocketReaction reaction)
    {
        if (reaction.UserId == _client.CurrentUser.Id) return;

        var channel = await cachedChannel.GetOrDownloadAsync() as SocketTextChannel;
        if (channel?.CategoryId is null) return;

        ulong guildId = channel.Guild.Id;
        if (!await _rpRating.IsRpCategoryAsync(guildId, channel.CategoryId))
            return;

        string emoteName = reaction.Emote.Name;
        if (emoteName != "👍" && emoteName != "👎")
            return;

        var message = await cachedMessage.GetOrDownloadAsync();
        if (message is null || message.Author.IsBot) return;

        var reactorUser = _client.GetUser(reaction.UserId);
        if (reactorUser is null) return;

        if (!await CheckCooldownAsync(guildId, reactorUser, channel, message, reaction.Emote))
            return;

        if (emoteName == "👍")
        {
            await _progressRepo.ModifyRpLikesAsync(guildId, message.Author.Id, deltaLikes: 1, deltaDislikes: 0);
        }
        else if (emoteName == "👎")
        {
            await _progressRepo.ModifyRpLikesAsync(guildId, message.Author.Id, deltaLikes: 0, deltaDislikes: 1);
        }

        _cooldowns[(guildId, reaction.UserId)] = DateTimeOffset.UtcNow;
    }

    public async Task RemoveReactionLikeAsync(Cacheable<IUserMessage, ulong> cachedMessage, Cacheable<IMessageChannel, ulong> cachedChannel, SocketReaction reaction)
    {
        if (reaction.UserId == _client.CurrentUser.Id) return;

        var channel = await cachedChannel.GetOrDownloadAsync() as SocketTextChannel;
        if (channel?.CategoryId is null) return;

        ulong guildId = channel.Guild.Id;
        if (!await _rpRating.IsRpCategoryAsync(guildId, channel.CategoryId))
            return;

        string emoteName = reaction.Emote.Name;
        if (emoteName != "👍" && emoteName != "👎")
            return;

        var message = await cachedMessage.GetOrDownloadAsync();
        if (message is null || message.Author.IsBot) return;

        if (emoteName == "👍")
        {
            await _progressRepo.ModifyRpLikesAsync(guildId, message.Author.Id, deltaLikes: -1, deltaDislikes: 0);
        }
        else if (emoteName == "👎")
        {
            await _progressRepo.ModifyRpLikesAsync(guildId, message.Author.Id, deltaLikes: 0, deltaDislikes: -1);
        }
    }
}
