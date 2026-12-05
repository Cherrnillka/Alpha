using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed class SlotGameModal : IModal
{
    public string Title => "Запуск рулетки слотов";

    [InputLabel("Размер поля (3 или 5)")]
    [ModalTextInput("mode", TextInputStyle.Short, "Введите 3 (для 3x3) или 5 (для 5x5)", maxLength: 2)]
    public string Mode { get; set; } = "3";

    [InputLabel("Ставка (от 25 до 10000)")]
    [ModalTextInput("bet", TextInputStyle.Short, "Например: 100", maxLength: 10)]
    public string Bet { get; set; } = string.Empty;
}
