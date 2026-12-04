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

        var guildCfg = _settings.GetGuildConfig(guildChannel.Guild.Id);
        var staffSrv = guildCfg.StaffServer;
        var mainRoles = guildCfg.Roles;

        // Если отдельный стафф-сервер не задан, разрешаем пересылку в каналы текущего сервера
        ulong targetGuildId = staffSrv.GuildId != 0 ? staffSrv.GuildId : guildChannel.Guild.Id;
        var staffGuild = _client.GetGuild(targetGuildId);
        if (staffGuild is null) return;

        string redacted = message.Content
            .Replace($"<@&{mainRoles.Moderator}>", "Модераторы")
            .Replace($"<@&{mainRoles.Helper}>", "Хелперы")
            .Replace($"<@&{mainRoles.Anketolog}>", "Анкетологи")
            .Replace($"<@&{mainRoles.Master}>", "Мастера");

        string jumpUrl = message.GetJumpUrl();

        async Task ForwardPingAsync(ulong mainRoleId, ulong devChannelId, ulong devRoleId)
        {
            if (mainRoleId == 0 || devChannelId == 0 || !message.Content.Contains(mainRoleId.ToString()))
                return;

            if (staffGuild.GetTextChannel(devChannelId) is SocketTextChannel pingChannel)
            {
                string roleMention = devRoleId != 0 ? $"<@&{devRoleId}> " : string.Empty;
                var pingContainer = new ContainerBuilder().WithAccentColor(guildCfg.MainColor).WithTextDisplay($"## 📡 Вызов Персонала\n{roleMention}{jumpUrl}\n\n{redacted}");
                await pingChannel.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(pingContainer).Build());
            }
        }

        await ForwardPingAsync(mainRoles.Moderator, staffSrv.Channels.ModeratorPing, staffSrv.Roles.ModeratorPing);
        await ForwardPingAsync(mainRoles.Helper, staffSrv.Channels.HelperPing, staffSrv.Roles.HelperPing);
        await ForwardPingAsync(mainRoles.Anketolog, staffSrv.Channels.AnketologPing, staffSrv.Roles.AnketologPing);
        await ForwardPingAsync(mainRoles.Master, staffSrv.Channels.MasterPing, staffSrv.Roles.MasterPing);
    }
}
