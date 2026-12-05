using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.Tickets;

public sealed class TicketMemberTargetModal : IModal
{
    public string Title => "Управление участниками тикета";

    [InputLabel("ID или @упоминание пользователя")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID игрока или сотрудника", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;
}
