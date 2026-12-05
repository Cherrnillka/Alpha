using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.Development;

public sealed class DevGuildInspectModal : IModal
{
    public string Title => "Инспектор Сервера (Guild)";

    [InputLabel("ID сервера (Guild ID)")]
    [ModalTextInput("guild_id", TextInputStyle.Short, "Числовой ID сервера Discord", maxLength: 30)]
    public string GuildId { get; set; } = string.Empty;

    [InputLabel("Действие: 'обзор' или 'покинуть'")]
    [RequiredInput(false)]
    [ModalTextInput("action", TextInputStyle.Short, "По умолчанию: обзор", maxLength: 20)]
    public string Action { get; set; } = "обзор";
}
