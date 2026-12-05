using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class ApproveForumCharacterModal : IModal
{
    public string Title => "Принятие анкеты (Тег: Принято)";

    [InputLabel("Имя персонажа")]
    [ModalTextInput("char_name", TextInputStyle.Short, "Например: Санс", maxLength: 60)]
    public string CharName { get; set; } = string.Empty;

    [InputLabel("Вселенная (AU)")]
    [ModalTextInput("char_au", TextInputStyle.Short, "Например: Undertale", maxLength: 60)]
    public string CharAu { get; set; } = string.Empty;

    [InputLabel("ID владельца (пусто = автор ветки форума)")]
    [RequiredInput(false)]
    [ModalTextInput("owner_id", TextInputStyle.Short, "Оставьте пустым для автора выбранной ветки", maxLength: 30)]
    public string OwnerId { get; set; } = string.Empty;

    [InputLabel("Комментарий в ветку анкеты (необязательно)")]
    [RequiredInput(false)]
    [ModalTextInput("comment", TextInputStyle.Paragraph, "Пожелания или комментарий к принятой анкете...", maxLength: 600)]
    public string Comment { get; set; } = string.Empty;
}
