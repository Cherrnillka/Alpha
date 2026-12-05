using Discord.Interactions;

namespace AlphaBot.Modules.ServerSetup;

public sealed partial class ServerSetupModule
{
    [ModalInteraction("modal_setup:pings")]
    public async Task OnStaffPingsModalAsync(SetupStaffPingModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);

        ulong.TryParse(modal.StaffGuildId.Trim(), out ulong staffGuildId);
        ulong.TryParse(modal.ChannelId.Trim(), out ulong chanId);
        ulong.TryParse(modal.RoleId.Trim(), out ulong roleId);

        cfg.StaffServer.GuildId = staffGuildId == 0 ? guildId : staffGuildId;
        string pType = modal.PingType.Trim().ToLowerInvariant();

        if (pType.StartsWith("mod"))
        {
            cfg.StaffServer.Channels.ModeratorPing = chanId;
            cfg.StaffServer.Roles.ModeratorPing = roleId;
        }
        else if (pType.StartsWith("help"))
        {
            cfg.StaffServer.Channels.HelperPing = chanId;
            cfg.StaffServer.Roles.HelperPing = roleId;
        }
        else if (pType.StartsWith("ank"))
        {
            cfg.StaffServer.Channels.AnketologPing = chanId;
            cfg.StaffServer.Roles.AnketologPing = roleId;
        }
        else
        {
            cfg.StaffServer.Channels.MasterPing = chanId;
            cfg.StaffServer.Roles.MasterPing = roleId;
        }

        await settings.SaveGuildConfigAsync(guildId, cfg);
        await RenderSetupTabAsync("style", isUpdate: true, notice: "✅ Маршрутизация пинга стаффа сохранена!");
    }
}
