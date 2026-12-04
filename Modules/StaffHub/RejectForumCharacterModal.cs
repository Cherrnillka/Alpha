using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class RejectForumCharacterModal : IModal
{
    public string Title => "Отклонение анкеты (Тег: Отклонено)";

    [InputLabel("Причина отклонения / Что нужно исправить")]
    [RequiredInput(false)]
    [ModalTextInput("reason", TextInputStyle.Paragraph, "Укажите замечания по анкете (оставьте пустым, если уже написали)...", maxLength: 1000)]
    public string Reason { get; set; } = string.Empty;

    [InputLabel("Закрыть ветку от сообщений? (да / нет)")]
    [RequiredInput(false)]
    [ModalTextInput("lock_thread", TextInputStyle.Short, "По умолчанию: нет (чтобы автор мог доработать)", maxLength: 10)]
    public string LockThread { get; set; } = "нет";
}
