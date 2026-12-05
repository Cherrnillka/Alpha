using AlphaBot.Configuration;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.Services;

public sealed class StaffPingService
{
    private readonly DiscordSocketClient _client;
    private readonly SettingsManager _settings;

    public StaffPingService(DiscordSocketClient client, SettingsManager settings)
    {
        _client = client;
        _settings = settings;
    }

    public async Task ProcessPingAsync(SocketMessage message)
    {
        if (message.Author.IsBot || message.Channel is not SocketGuildChannel guildChannel)
            return;

        // Быстрый выход без аллокаций строк, если в сообщении вообще нет упоминаний ролей
        if (!message.Content.Contains("<@&", StringComparison.Ordinal))
            return;

        var guildCfg = _settings.GetGuildConfig(guildChannel.Guild.Id);
        var staffSrv = guildCfg.StaffServer;
        var mainRoles = guildCfg.Roles;

        bool hasMod = mainRoles.Moderator != 0 && staffSrv.Channels.ModeratorPing != 0 && message.Content.Contains($"<@&{mainRoles.Moderator}>", StringComparison.Ordinal);
        bool hasHelper = mainRoles.Helper != 0 && staffSrv.Channels.HelperPing != 0 && message.Content.Contains($"<@&{mainRoles.Helper}>", StringComparison.Ordinal);
        bool hasAnketolog = mainRoles.Anketolog != 0 && staffSrv.Channels.AnketologPing != 0 && message.Content.Contains($"<@&{mainRoles.Anketolog}>", StringComparison.Ordinal);
        bool hasMaster = mainRoles.Master != 0 && staffSrv.Channels.MasterPing != 0 && message.Content.Contains($"<@&{mainRoles.Master}>", StringComparison.Ordinal);

        if (!hasMod && !hasHelper && !hasAnketolog && !hasMaster)
            return;

        ulong targetGuildId = staffSrv.GuildId != 0 ? staffSrv.GuildId : guildChannel.Guild.Id;
        var staffGuild = _client.GetGuild(targetGuildId);
        if (staffGuild is null) return;

        string redacted = message.Content
            .Replace($"<@&{mainRoles.Moderator}>", "Модераторы")
            .Replace($"<@&{mainRoles.Helper}>", "Хелперы")
            .Replace($"<@&{mainRoles.Anketolog}>", "Анкетологи")
            .Replace($"<@&{mainRoles.Master}>", "Мастера");

        string jumpUrl = message.GetJumpUrl();

        async Task ForwardPingAsync(bool shouldForward, ulong devChannelId, ulong devRoleId)
        {
            if (!shouldForward) return;

            if (staffGuild.GetTextChannel(devChannelId) is SocketTextChannel pingChannel)
            {
                string roleMention = devRoleId != 0 ? $"<@&{devRoleId}> " : string.Empty;
                var pingContainer = new ContainerBuilder()
                    .WithAccentColor(guildCfg.MainColor)
                    .WithTextDisplay($"## 📡 Вызов Персонала\n{roleMention}{jumpUrl}\n\n{redacted}");
                await pingChannel.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(pingContainer).Build());
            }
        }

        await ForwardPingAsync(hasMod, staffSrv.Channels.ModeratorPing, staffSrv.Roles.ModeratorPing);
        await ForwardPingAsync(hasHelper, staffSrv.Channels.HelperPing, staffSrv.Roles.HelperPing);
        await ForwardPingAsync(hasAnketolog, staffSrv.Channels.AnketologPing, staffSrv.Roles.AnketologPing);
        await ForwardPingAsync(hasMaster, staffSrv.Channels.MasterPing, staffSrv.Roles.MasterPing);
    }
}
