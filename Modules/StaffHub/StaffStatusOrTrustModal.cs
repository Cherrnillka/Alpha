using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class StaffStatusOrTrustModal : IModal
{
    public string Title => "Статус Стаффа / Доверие Анкетологов";

    [InputLabel("ID пользователя (пусто = для себя)")]
    [RequiredInput(false)]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID пользователя", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;

    [InputLabel("Новый статус ИЛИ 'доверие да'/'доверие нет'")]
    [ModalTextInput("value", TextInputStyle.Short, "Напр.: Онлайн / Отпуск / доверие да / доверие нет", maxLength: 60)]
    public string Value { get; set; } = string.Empty;
}
