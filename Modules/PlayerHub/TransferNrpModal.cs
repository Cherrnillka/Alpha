using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed class TransferNrpModal : IModal
{
    public string Title => "Перевод НРП монет";

    [InputLabel("ID или @упоминание получателя")]
    [ModalTextInput("target_id", TextInputStyle.Short, "Например: 1028041181478780948", maxLength: 30)]
    public string TargetUser { get; set; } = string.Empty;

    [InputLabel("Сумма перевода")]
    [ModalTextInput("amount", TextInputStyle.Short, "Например: 500", maxLength: 15)]
    public string Amount { get; set; } = string.Empty;
}
