using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed class TransferRpItemModal : IModal
{
    public string Title => "Передача предмета из инвентаря";

    [InputLabel("ID получателя")]
    [ModalTextInput("target_id", TextInputStyle.Short, "Discord ID игрока", maxLength: 30)]
    public string TargetId { get; set; } = string.Empty;

    [InputLabel("Точное название предмета")]
    [ModalTextInput("item_name", TextInputStyle.Short, "Название предмета", maxLength: 80)]
    public string ItemName { get; set; } = string.Empty;

    [InputLabel("Количество")]
    [ModalTextInput("amount", TextInputStyle.Short, "Например: 1", maxLength: 10)]
    public string Amount { get; set; } = "1";
}
