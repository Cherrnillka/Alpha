using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed class TagManageModal : IModal
{
    public string Title => "Управление тегами (.тег)";

    [InputLabel("Название тега (без точки)")]
    [ModalTextInput("tag_name", TextInputStyle.Short, "До 12 символов (или больше с Premium)", maxLength: 40)]
    public string TagName { get; set; } = string.Empty;

    [InputLabel("Текст ответа (оставьте пустым для удаления)")]
    [RequiredInput(false)]
    [ModalTextInput("tag_value", TextInputStyle.Paragraph, "Текст, которым ответит бот (пусто = удалить тег)", maxLength: 1500)]
    public string TagValue { get; set; } = string.Empty;
}
