using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class GmAddCurrencyModal : IModal
{
    public string Title => "Начисление / Снятие РП-валюты";

    [InputLabel("ID игрока")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID получателя", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;

    [InputLabel("Количество (можно с минусом)")]
    [ModalTextInput("amount", TextInputStyle.Short, "Например: 100 или -50", maxLength: 12)]
    public string Amount { get; set; } = string.Empty;

    [InputLabel("Название валюты")]
    [ModalTextInput("currency", TextInputStyle.Short, "Например: Золото", maxLength: 40)]
    public string Currency { get; set; } = string.Empty;
}
