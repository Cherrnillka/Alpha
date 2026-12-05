using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class GmAddRpCategoryModal : IModal
{
    public string Title => "Добавление РП-категории";

    [InputLabel("ID категории Discord")]
    [ModalTextInput("cat_id", TextInputStyle.Short, "Числовой ID категории каналов", maxLength: 30)]
    public string CategoryId { get; set; } = string.Empty;
}
