using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.Development;

public sealed class DevSafePrivilegesModal : IModal
{
    public string Title => "Управление Premium, Слотами и Варнами";

    [InputLabel("ID сервера (Guild ID)")]
    [ModalTextInput("guild_id", TextInputStyle.Short, "Числовой ID сервера Discord", maxLength: 30)]
    public string GuildId { get; set; } = string.Empty;

    [InputLabel("ID игрока")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID игрока", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;

    [InputLabel("Статус Premium (да / нет / пропустить)")]
    [RequiredInput(false)]
    [ModalTextInput("premium", TextInputStyle.Short, "Введите 'да' или 'нет'", maxLength: 15)]
    public string Premium { get; set; } = string.Empty;

    [InputLabel("Базовое число слотов персонажей (напр. 2)")]
    [RequiredInput(false)]
    [ModalTextInput("max_slots", TextInputStyle.Short, "Оставьте пустым, чтобы не менять", maxLength: 5)]
    public string MaxSlots { get; set; } = string.Empty;

    [InputLabel("Очистить все варны и РП-блок? (да / нет)")]
    [RequiredInput(false)]
    [ModalTextInput("clear_warns", TextInputStyle.Short, "Введите 'да' для полной амнистии игрока", maxLength: 10)]
    public string ClearWarns { get; set; } = string.Empty;
}
