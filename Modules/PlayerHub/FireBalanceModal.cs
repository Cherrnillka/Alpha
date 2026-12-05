using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed class FireBalanceModal : IModal
{
    public string Title => "Попытка поджога кошелька (200 монет)";

    [InputLabel("ID или @упоминание цели")]
    [ModalTextInput("target_id", TextInputStyle.Short, "Укажите ID игрока", maxLength: 30)]
    public string TargetUser { get; set; } = string.Empty;
}
