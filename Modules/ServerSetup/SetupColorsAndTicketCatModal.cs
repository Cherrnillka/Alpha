using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.ServerSetup;

public sealed class SetupColorsAndTicketCatModal : IModal
{
    public string Title => "Цвета, Эмодзи и Категория Тикетов";

    [InputLabel("Основной цвет (HEX, напр. AF69EF)")]
    [RequiredInput(false)]
    [ModalTextInput("main_color", TextInputStyle.Short, "Например: AF69EF", maxLength: 12)]
    public string MainColor { get; set; } = string.Empty;

    [InputLabel("Премиум цвет (HEX, напр. FFDDF0)")]
    [RequiredInput(false)]
    [ModalTextInput("prem_color", TextInputStyle.Short, "Например: FFDDF0", maxLength: 12)]
    public string PremiumColor { get; set; } = string.Empty;

    [InputLabel("Эмодзи валюты сервера")]
    [RequiredInput(false)]
    [ModalTextInput("coin_emoji", TextInputStyle.Short, "Например: 🪙", maxLength: 40)]
    public string CoinEmoji { get; set; } = string.Empty;

    [InputLabel("ID категории для создания тикетов Мастеров")]
    [RequiredInput(false)]
    [ModalTextInput("ticket_cat", TextInputStyle.Short, "Числовой ID категории Discord", maxLength: 30)]
    public string TicketCategoryId { get; set; } = string.Empty;
}
