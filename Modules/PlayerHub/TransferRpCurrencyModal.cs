using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed class TransferRpCurrencyModal : IModal
{
    public string Title => "Передача РП-валюты";

    [InputLabel("ID получателя")]
    [ModalTextInput("target_id", TextInputStyle.Short, "Discord ID игрока", maxLength: 30)]
    public string TargetId { get; set; } = string.Empty;

    [InputLabel("Количество")]
    [ModalTextInput("amount", TextInputStyle.Short, "Целое число", maxLength: 10)]
    public string Amount { get; set; } = string.Empty;

    [InputLabel("Название валюты")]
    [ModalTextInput("currency", TextInputStyle.Short, "Например: Золото", maxLength: 40)]
    public string Currency { get; set; } = string.Empty;
}
