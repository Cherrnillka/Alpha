using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed class ValentineModal : IModal
{
    public string Title => "Отправить анонимную валентинку 💌";

    [InputLabel("ID или @упоминание получателя")]
    [ModalTextInput("target_id", TextInputStyle.Short, "Discord ID получателя", maxLength: 30)]
    public string TargetId { get; set; } = string.Empty;

    [InputLabel("Текст вашей валентинки")]
    [ModalTextInput("message", TextInputStyle.Paragraph, "Напишите тёплые слова...", maxLength: 900)]
    public string Message { get; set; } = string.Empty;
}
