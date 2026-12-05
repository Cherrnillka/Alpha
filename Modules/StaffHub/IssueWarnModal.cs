using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class IssueWarnModal : IModal
{
    public string Title => "Выдача предупреждения (Варн)";

    [InputLabel("ID или @упоминание нарушителя")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID игрока", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;

    [InputLabel("Вес варна (баллы, от 1 до 3)")]
    [ModalTextInput("grade", TextInputStyle.Short, "При 3 баллах суммарно выдаётся бан", maxLength: 5)]
    public string Grade { get; set; } = "1";

    [InputLabel("Причина предупреждения")]
    [ModalTextInput("reason", TextInputStyle.Paragraph, "Укажите пункт правил или описание нарушения", maxLength: 500)]
    public string Reason { get; set; } = string.Empty;
}
