using System.Collections.Concurrent;
using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.Services;

public sealed class RpRatingService(
    RpProgressRepository progressRepo,
    NrpRepository nrpRepo,
    SettingsManager settings)
{
    private readonly ConcurrentDictionary<ulong, HashSet<ulong>> _cachedCategoriesByGuild = new();
    private readonly Lock _cacheLock = new();

    private async Task<HashSet<ulong>> GetOrLoadGuildCategoriesAsync(ulong guildId)
    {
        if (_cachedCategoriesByGuild.TryGetValue(guildId, out var set))
            return set;

        var loaded = await progressRepo.GetRpCategoriesAsync(guildId);
        _cachedCategoriesByGuild[guildId] = loaded;
        return loaded;
    }

    public async Task AddRpCategoryAsync(ulong guildId, ulong categoryId)
    {
        var set = await GetOrLoadGuildCategoriesAsync(guildId);
        await progressRepo.AddRpCategoryAsync(guildId, categoryId);
        lock (_cacheLock)
        {
            set.Add(categoryId);
        }
    }

    public async Task<bool> IsRpCategoryAsync(ulong guildId, ulong? categoryId)
    {
        if (categoryId is null or 0) return false;
        var set = await GetOrLoadGuildCategoriesAsync(guildId);
        lock (_cacheLock)
        {
            return set.Contains(categoryId.Value);
        }
    }

    public async Task ChangeXpAsync(IMessage message, int length, int modifier = 1)
    {
        if (message.Channel is not SocketTextChannel textChannel || textChannel.CategoryId is null)
            return;

        ulong guildId = textChannel.Guild.Id;
        if (!await IsRpCategoryAsync(guildId, textChannel.CategoryId))
            return;

        long deltaSymbols = (long)length * modifier;
        await progressRepo.AddRpXpSymbolsAsync(guildId, message.Author.Id, deltaSymbols);
    }

    public async Task HandleMemberSlotRolesUpdateAsync(SocketGuildUser before, SocketGuildUser after)
    {
        ulong guildId = after.Guild.Id;
        var guildCfg = settings.GetGuildConfig(guildId);
        ulong secondSlotId = guildCfg.Ids.SecondSlotRole;
        ulong thirdSlotId = guildCfg.Ids.ThirdSlotRole;
        if (secondSlotId == 0 && thirdSlotId == 0) return;

        var beforeRoleIds = before.Roles.Select(r => r.Id).ToHashSet();
        var afterRoleIds = after.Roles.Select(r => r.Id).ToHashSet();

        if (beforeRoleIds.SetEquals(afterRoleIds)) return;

        int addedSlots = afterRoleIds.Except(beforeRoleIds).Count(id => id == secondSlotId || id == thirdSlotId);
        if (addedSlots > 0)
        {
            await nrpRepo.UpdateMaxCharSlotsAsync(guildId, after.Id, addedSlots);
        }

        int removedSlots = beforeRoleIds.Except(afterRoleIds).Count(id => id == secondSlotId || id == thirdSlotId);
        if (removedSlots > 0)
        {
            await nrpRepo.UpdateMaxCharSlotsAsync(guildId, after.Id, -removedSlots);
        }
    }
}
