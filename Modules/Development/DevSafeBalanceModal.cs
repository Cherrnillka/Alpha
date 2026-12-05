using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.Development;

public sealed class DevSafeBalanceModal : IModal
{
    public string Title => "Безопасное Управление Балансом";

    [InputLabel("ID сервера (Guild ID)")]
    [ModalTextInput("guild_id", TextInputStyle.Short, "Числовой ID сервера Discord", maxLength: 30)]
    public string GuildId { get; set; } = string.Empty;

    [InputLabel("ID игрока (или 'все' для всего сервера)")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID игрока или слово 'все'", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;

    [InputLabel("Новое значение баланса НРП монет")]
    [ModalTextInput("balance", TextInputStyle.Short, "Например: 5000", maxLength: 15)]
    public string Balance { get; set; } = string.Empty;
}
