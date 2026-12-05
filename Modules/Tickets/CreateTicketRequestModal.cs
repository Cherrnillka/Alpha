using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.Tickets;

public sealed class CreateTicketRequestModal : IModal
{
    public string Title => "Заявка на помощь Мастера";

    [InputLabel("Тема обращения (кратко)")]
    [ModalTextInput("topic", TextInputStyle.Short, "Напр.: Запрос Мастера на квест / Награда / Вопрос по РП", maxLength: 100)]
    public string Topic { get; set; } = string.Empty;

    [InputLabel("Необходимые ссылки (анкета, пост и т.д.)")]
    [RequiredInput(false)]
    [ModalTextInput("links", TextInputStyle.Paragraph, "Ссылки на анкету, РП-посты или обсуждение (необязательно)", maxLength: 600)]
    public string Links { get; set; } = string.Empty;

    [InputLabel("Подробные детали ситуации")]
    [ModalTextInput("details", TextInputStyle.Paragraph, "Опишите суть запроса, предысторию и желаемый результат...", maxLength: 1500)]
    public string Details { get; set; } = string.Empty;
}
