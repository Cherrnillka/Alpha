using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class GmAddItemModal : IModal
{
    public string Title => "Выдача предмета в РП-инвентарь";

    [InputLabel("ID игрока")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID получателя", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;

    [InputLabel("Название предмета")]
    [ModalTextInput("item_name", TextInputStyle.Short, "Название предмета", maxLength: 80)]
    public string ItemName { get; set; } = string.Empty;

    [InputLabel("Описание предмета (до 950 симв.)")]
    [ModalTextInput("item_desc", TextInputStyle.Paragraph, "Свойства и описание предмета", maxLength: 950)]
    public string ItemDesc { get; set; } = string.Empty;

    [InputLabel("Количество")]
    [ModalTextInput("amount", TextInputStyle.Short, "Например: 1", maxLength: 10)]
    public string Amount { get; set; } = "1";
}
