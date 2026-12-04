using System.Text.RegularExpressions;
using AlphaBot.Data.Models;
using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:reg_staff")]
    public async Task OnRegisterStaffModalAsync(RegisterStaffModal modal)
    {
        ulong guildId = Context.Guild.Id;
        ulong targetId = ParseDiscordId(modal.UserId);
        if (targetId == 0)
        {
            await RenderStaffTabAsync("cards", isUpdate: true, notice: "❌ Укажите корректный ID сотрудника.");
            return;
        }

        if (string.IsNullOrWhiteSpace(modal.NameAndAge))
        {
            bool deleted = await staffRepo.DeleteAsync(guildId, targetId);
            await RenderStaffTabAsync("cards", isUpdate: true, notice: deleted
                ? $"🗑️ Карточка сотрудника <@{targetId}> удалена."
                : "❌ Карточка не найдена.");
            return;
        }

        var nameAgeParts = modal.NameAndAge.Split(',', 2, StringSplitOptions.TrimEntries);
        string name = Regex.Replace(nameAgeParts[0], @"['""]", "");
        int age = nameAgeParts.Length > 1 && int.TryParse(nameAgeParts[1], out int parsedAge) ? parsedAge : 18;

        var compRoleParts = modal.CompetenceAndRole.Split(',', 2, StringSplitOptions.TrimEntries);
        string comp = compRoleParts.Length > 0 ? compRoleParts[0] : "Сотрудник";
        ulong roleId = compRoleParts.Length > 1 ? ParseDiscordId(compRoleParts[1]) : 0;

        var record = new StaffRecord
        {
            GuildId = guildId,
            UserId = targetId,
            Name = name,
            Age = age,
            Description = modal.Description.Trim(),
            Competence = comp,
            Vocation = roleId,
            Exp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Status = "Оффлайн",
            Schedule = modal.Schedule.Trim(),
            Admin = Context.User.Id
        };

        await staffRepo.RegisterAsync(record);
        await RenderStaffTabAsync("cards", isUpdate: true, notice: $"✅ Карточка сотрудника <@{targetId}> (**{name}**, {comp}) сохранена!");
    }
}
