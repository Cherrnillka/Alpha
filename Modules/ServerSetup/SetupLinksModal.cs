using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.ServerSetup;

public sealed class SetupLinksModal : IModal
{
    public string Title => "Ссылки приветствий и правил сервера";

    [InputLabel("Ссылка приветствия (Arrival)")]
    [RequiredInput(false)]
    [ModalTextInput("arrival", TextInputStyle.Short, "URL или оставьте пустым", maxLength: 200)]
    public string Arrival { get; set; } = string.Empty;

    [InputLabel("Гайд для новичков 1 (WelcomeGuide1)")]
    [RequiredInput(false)]
    [ModalTextInput("guide1", TextInputStyle.Short, "URL или оставьте пустым", maxLength: 200)]
    public string Guide1 { get; set; } = string.Empty;

    [InputLabel("Гайд для новичков 2 (WelcomeGuide2)")]
    [RequiredInput(false)]
    [ModalTextInput("guide2", TextInputStyle.Short, "URL или оставьте пустым", maxLength: 200)]
    public string Guide2 { get; set; } = string.Empty;

    [InputLabel("Правила создания тикетов (TicketGuidelines)")]
    [RequiredInput(false)]
    [ModalTextInput("ticket_rules", TextInputStyle.Short, "URL или оставьте пустым", maxLength: 200)]
    public string TicketGuidelines { get; set; } = string.Empty;
}
