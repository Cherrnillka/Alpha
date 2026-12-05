using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

/// <summary>
/// Индивидуальные настройки текста, оформления и кнопки панели тикетов для каждого сервера.
/// </summary>
public sealed class TicketPanelConfig
{
    public const string DefaultTitle = "📩 Служба ролевой поддержки и вызова Мастера";

    public const string DefaultRules =
        "> - 1. **Не создавайте тикеты для мелких ситуаций**. Простые регистрации, бармены, слабые или средние NPC — всё это вы можете отыграть сами, если придерживаетесь {bounds} Но если вы рассчитываете на «награду», пинганите Мастера, кратко опишите ситуацию, прикрепите ссылки — он оценит её возможность и решит, заслужили ли вы.\n" +
        "> - 2. **Прокачка требует не только логики, но и стараний**. Даже если ваш запрос логически обоснован, без должных усилий он может быть отклонён. Учитывайте это при создании тикета.\n" +
        "> - 3. **Инициатива в отыгрыше — на вас**. Если вы запрашиваете Мастера для отыгровки, сначала подтолкните своего персонажа к нужной ситуации. Мастер не будет создавать события на пустом месте.";

    public const string DefaultPrompt =
        "Приветствуем в службе ролевой поддержки!\nЗдесь вы можете запросить помощь Мастеров с любым вашим вопросом в РП!\nНажмите на кнопку ниже для заполнения формы заявки 👇";

    public const string DefaultButtonLabel = "Запросить помощь Мастера";
    public const string DefaultButtonEmoji = "📩";

    public const string DefaultWelcomeTemplate =
        "Согласование и разбор вашей ситуации будет проходить в этом чате. Пожалуйста, ожидайте ответа Мастера и старайтесь не засорять канал.";

    [JsonPropertyName("PanelTitle")]
    public string PanelTitle
    {
        get => field;
        set => field = string.IsNullOrWhiteSpace(value) ? DefaultTitle : value.Trim();
    } = DefaultTitle;

    [JsonPropertyName("RulesText")]
    public string RulesText
    {
        get => field;
        set => field = string.IsNullOrWhiteSpace(value) ? DefaultRules : value.Trim();
    } = DefaultRules;

    [JsonPropertyName("PromptText")]
    public string PromptText
    {
        get => field;
        set => field = string.IsNullOrWhiteSpace(value) ? DefaultPrompt : value.Trim();
    } = DefaultPrompt;

    [JsonPropertyName("ButtonLabel")]
    public string ButtonLabel
    {
        get => field;
        set => field = string.IsNullOrWhiteSpace(value) ? DefaultButtonLabel : value.Trim();
    } = DefaultButtonLabel;

    [JsonPropertyName("ButtonEmoji")]
    public string ButtonEmoji
    {
        get => field;
        set => field = string.IsNullOrWhiteSpace(value) ? DefaultButtonEmoji : value.Trim();
    } = DefaultButtonEmoji;

    [JsonPropertyName("WelcomeTemplate")]
    public string WelcomeTemplate
    {
        get => field;
        set => field = string.IsNullOrWhiteSpace(value) ? DefaultWelcomeTemplate : value.Trim();
    } = DefaultWelcomeTemplate;
}
