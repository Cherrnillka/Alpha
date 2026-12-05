using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.Tickets;

public sealed class CloseTicketModal : IModal
{
    public string Title => "Закрытие тикета";

    [InputLabel("Итог / Причина закрытия (необязательно)")]
    [RequiredInput(false)]
    [ModalTextInput("resolution", TextInputStyle.Paragraph, "Краткий вердикт Мастера или причина закрытия обращения...", maxLength: 800)]
    public string Resolution { get; set; } = string.Empty;
}
