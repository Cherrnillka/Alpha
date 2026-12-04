using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.ServerSetup;

public sealed class SetupStaffPingModal : IModal
{
    public string Title => "Маршрутизация пингов стаффа";

    [InputLabel("ID стафф-сервера (0 = текущий сервер)")]
    [ModalTextInput("staff_guild", TextInputStyle.Short, "0 или ID отдельного стафф-сервера", maxLength: 30)]
    public string StaffGuildId { get; set; } = "0";

    [InputLabel("Тип: Moderator / Helper / Anketolog / Master")]
    [ModalTextInput("ping_type", TextInputStyle.Short, "Например: Moderator", maxLength: 30)]
    public string PingType { get; set; } = "Moderator";

    [InputLabel("ID канала для пересылки пинга")]
    [ModalTextInput("chan_id", TextInputStyle.Short, "Числовой ID текстового канала", maxLength: 30)]
    public string ChannelId { get; set; } = string.Empty;

    [InputLabel("ID пингуемой роли")]
    [ModalTextInput("role_id", TextInputStyle.Short, "Числовой ID роли", maxLength: 30)]
    public string RoleId { get; set; } = string.Empty;
}
