using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class CreateOrGrantAchivModal : IModal
{
    public string Title => "Управление Достижениями";

    [InputLabel("ID достижения (число)")]
    [ModalTextInput("achiv_id", TextInputStyle.Short, "Например: 1", maxLength: 10)]
    public string AchivId { get; set; } = string.Empty;

    [InputLabel("ID игрока (для выдачи/изъятия)")]
    [RequiredInput(false)]
    [ModalTextInput("user_id", TextInputStyle.Short, "Оставьте пустым при создании нового достижения", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;

    [InputLabel("Эмодзи и Название (при создании) OR 'забрать'")]
    [RequiredInput(false)]
    [ModalTextInput("name_emoji", TextInputStyle.Short, "Напр.: 🏆 Первопроходец (или слово 'забрать')", maxLength: 80)]
    public string NameAndEmoji { get; set; } = string.Empty;

    [InputLabel("Описание достижения (при создании)")]
    [RequiredInput(false)]
    [ModalTextInput("descr", TextInputStyle.Paragraph, "За что выдаётся это достижение", maxLength: 400)]
    public string Description { get; set; } = string.Empty;
}
