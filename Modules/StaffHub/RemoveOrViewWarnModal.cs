using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class RemoveOrViewWarnModal : IModal
{
    public string Title => "Просмотр / Снятие варна";

    [InputLabel("ID или @упоминание пользователя")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID игрока", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;

    [InputLabel("Номер варна для удаления (пусто = просмотр)")]
    [RequiredInput(false)]
    [ModalTextInput("warn_id", TextInputStyle.Short, "Оставьте пустым, чтобы просто посмотреть варны", maxLength: 10)]
    public string WarnId { get; set; } = string.Empty;
}
