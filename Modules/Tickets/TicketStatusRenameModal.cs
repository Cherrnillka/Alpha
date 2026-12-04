using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.Tickets;

public sealed class TicketStatusRenameModal : IModal
{
    public string Title => "Статус и название тикета";

    [InputLabel("Новый статус тикета (необязательно)")]
    [RequiredInput(false)]
    [ModalTextInput("status", TextInputStyle.Short, "Напр.: На рассмотрении / Ожидает ответа игрока / В работе", maxLength: 60)]
    public string Status { get; set; } = string.Empty;

    [InputLabel("Новое название канала (необязательно)")]
    [RequiredInput(false)]
    [ModalTextInput("channel_name", TextInputStyle.Short, "Напр.: тикет-квест-руины", maxLength: 80)]
    public string ChannelName { get; set; } = string.Empty;
}
