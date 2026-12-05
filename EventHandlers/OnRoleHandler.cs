using AlphaBot.Configuration;
using AlphaBot.Services;
using Discord;
using Discord.Rest;
using Discord.WebSocket;

namespace AlphaBot.EventHandlers;

public sealed class OnRoleHandler
{
    private readonly DiscordSocketClient _client;
    private readonly SettingsManager _settings;
    private readonly RpRatingService _rpRating;

    public OnRoleHandler(DiscordSocketClient client, SettingsManager settings, RpRatingService rpRating)
    {
        _client = client;
        _settings = settings;
        _rpRating = rpRating;
    }

    public void Register()
    {
        _client.GuildMemberUpdated += OnGuildMemberUpdatedAsync;
    }

    private async Task OnGuildMemberUpdatedAsync(Cacheable<SocketGuildUser, ulong> beforeCache, SocketGuildUser after)
    {
        if (!beforeCache.HasValue) return;
        var before = beforeCache.Value;

        await _rpRating.HandleMemberSlotRolesUpdateAsync(before, after);

        var beforeRoles = before.Roles.Select(r => r.Id).ToHashSet();
        var afterRoles = after.Roles.Select(r => r.Id).ToHashSet();
        if (beforeRoles.SetEquals(afterRoles)) return;

        ulong guildId = after.Guild.Id;
        var guildCfg = _settings.GetGuildConfig(guildId);

        ulong blockRoleId = guildCfg.Roles.RpBlock;
        if (blockRoleId != 0 && (beforeRoles.Contains(blockRoleId) != afterRoles.Contains(blockRoleId)))
        {
            var auditLogs = await after.Guild.GetAuditLogsAsync(limit: 5, actionType: ActionType.MemberRoleUpdated).FlattenAsync();
            var matchingEntry = auditLogs.FirstOrDefault(e =>
                e.Data is MemberRoleAuditLogData roleData && roleData.Target.Id == after.Id);

            if (matchingEntry is not null && matchingEntry.User.Id != _client.CurrentUser.Id)
            {
                var ids = guildCfg.Ids;
                if (ids.BlockAlertChannel != 0 && _client.GetChannel(ids.BlockAlertChannel) is SocketTextChannel alertChannel)
                {
                    string actionWord = afterRoles.Contains(blockRoleId) ? "ДОБАВИЛ" : "СНЯЛ";
                    var alertContainer = new ContainerBuilder().WithAccentColor(Color.Red).WithTextDisplay($"## 🚨 ТРЕВОГА РОЛИ БЛОКА\nЭТОГО НА ДНО! {matchingEntry.User.Mention} **{actionWord}** РОЛЬ БЛОКА ДЛЯ {after.Mention}! <@&{ids.BlockAlertRole1}> <@&{ids.BlockAlertRole2}>");
                    await alertChannel.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(alertContainer).Build());
                }
            }
        }

        ulong sponsorRoleId = guildCfg.Roles.SponsorRightHand;
        if (sponsorRoleId != 0)
        {
            bool hadSponsor = beforeRoles.Contains(sponsorRoleId);
            bool hasSponsor = afterRoles.Contains(sponsorRoleId);

            if (hadSponsor && !hasSponsor && guildCfg.PremiumUsers.Contains(after.Id))
            {
                guildCfg.PremiumUsers.Remove(after.Id);
                await _settings.SaveGuildConfigAsync(guildId, guildCfg);
            }
            else if (!hadSponsor && hasSponsor && !guildCfg.PremiumUsers.Contains(after.Id))
            {
                guildCfg.PremiumUsers.Add(after.Id);
                await _settings.SaveGuildConfigAsync(guildId, guildCfg);
            }
        }
    }
}
