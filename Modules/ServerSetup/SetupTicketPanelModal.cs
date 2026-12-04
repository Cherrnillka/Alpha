using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.ServerSetup;

public sealed class SetupTicketPanelModal : IModal
{
    public string Title => "Конструктор текста панели тикетов";

    [InputLabel("Заголовок панели (пусто = не менять)")]
    [RequiredInput(false)]
    [ModalTextInput("panel_title", TextInputStyle.Short, "Напр.: 📩 Вызов Мастера (или 'сброс')", maxLength: 100)]
    public string PanelTitle { get; set; } = string.Empty;

    [InputLabel("Правила / Верхний блок текста ({bounds})")]
    [RequiredInput(false)]
    [ModalTextInput("rules_text", TextInputStyle.Paragraph, "Текст правил перед кнопкой (или 'сброс')", maxLength: 1800)]
    public string RulesText { get; set; } = string.Empty;

    [InputLabel("Описание / Призыв над кнопкой")]
    [RequiredInput(false)]
    [ModalTextInput("prompt_text", TextInputStyle.Paragraph, "Текст обращения к игрокам над кнопкой (или 'сброс')", maxLength: 1000)]
    public string PromptText { get; set; } = string.Empty;

    [InputLabel("Эмодзи и Текст кнопки через пробел")]
    [RequiredInput(false)]
    [ModalTextInput("btn_label", TextInputStyle.Short, "Напр.: 📩 Запросить помощь Мастера (или 'сброс')", maxLength: 80)]
    public string ButtonLabelAndEmoji { get; set; } = string.Empty;

    [InputLabel("Памятка внутри созданного канала тикета")]
    [RequiredInput(false)]
    [ModalTextInput("welcome_tpl", TextInputStyle.Paragraph, "Текст памятки внизу карточки тикета (или 'сброс')", maxLength: 1000)]
    public string WelcomeTemplate { get; set; } = string.Empty;
}
