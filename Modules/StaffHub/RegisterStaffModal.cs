using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed class RegisterStaffModal : IModal
{
    public string Title => "Регистрация / Удаление Карточки Стаффа";

    [InputLabel("ID сотрудника")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID сотрудника", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;

    [InputLabel("Имя и Возраст через запятую (пусто = удалить)")]
    [RequiredInput(false)]
    [ModalTextInput("name_age", TextInputStyle.Short, "Например: Иван, 20 (оставьте пустым для удаления)", maxLength: 60)]
    public string NameAndAge { get; set; } = string.Empty;

    [InputLabel("Должность и ID роли через запятую")]
    [RequiredInput(false)]
    [ModalTextInput("comp_role", TextInputStyle.Short, "Например: Модератор, 123456789012345678", maxLength: 80)]
    public string CompetenceAndRole { get; set; } = string.Empty;

    [InputLabel("Расписание активности")]
    [RequiredInput(false)]
    [ModalTextInput("schedule", TextInputStyle.Short, "Например: 14:00 - 22:00 МСК", maxLength: 80)]
    public string Schedule { get; set; } = string.Empty;

    [InputLabel("Описание сотрудника")]
    [RequiredInput(false)]
    [ModalTextInput("desc", TextInputStyle.Paragraph, "Краткая информация о сотруднике", maxLength: 500)]
    public string Description { get; set; } = string.Empty;
}
