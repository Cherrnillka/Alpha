using Discord.Interactions;

namespace AlphaBot.Modules.Development;

public sealed partial class DevPanelModule
{
    [ModalInteraction("modal_dev:privileges")]
    public async Task OnSafePrivilegesModalAsync(DevSafePrivilegesModal modal)
    {
        if (!IsAuthorizedDeveloper()) return;
        ulong guildId = ParseDiscordId(modal.GuildId);
        ulong userId = ParseDiscordId(modal.UserId);
        if (guildId == 0 || userId == 0)
        {
            await RenderDevDashboardAsync("users", isUpdate: true, notice: "❌ Укажите корректные числовые ID сервера и пользователя.");
            return;
        }

        var cfg = settings.GetGuildConfig(guildId);
        var changes = new List<string>();

        string prem = modal.Premium.Trim().ToLowerInvariant();
        if (prem == "да")
        {
            if (!cfg.PremiumUsers.Contains(userId)) cfg.PremiumUsers.Add(userId);
            await settings.SaveGuildConfigAsync(guildId, cfg);
            changes.Add("Выдан статус Premium 🔓");
        }
        else if (prem == "нет")
        {
            cfg.PremiumUsers.Remove(userId);
            await settings.SaveGuildConfigAsync(guildId, cfg);
            changes.Add("Снят статус Premium");
        }

        if (int.TryParse(modal.MaxSlots.Trim(), out int maxSlots) && maxSlots >= 1)
        {
            await nrpRepo.EnsureAccountAsync(guildId, userId);
            await devRepo.SetUserMaxSlotsAsync(guildId, userId, maxSlots);
            changes.Add($"Базовые слоты персонажей: `{maxSlots}`");
        }

        if (modal.ClearWarns.Trim().Equals("да", StringComparison.OrdinalIgnoreCase))
        {
            await devRepo.ClearAllUserWarnsAsync(guildId, userId);
            await modRepo.RemoveBlockedUserAsync(guildId, userId);
            var guild = client.GetGuild(guildId);
            var member = guild?.GetUser(userId);
            var blockRole = guild?.GetRole(cfg.Roles.RpBlock);
            if (member is not null && blockRole is not null && member.Roles.Contains(blockRole))
            {
                await member.RemoveRoleAsync(blockRole);
            }
            changes.Add("Очищены все варны и снят РП-блок");
        }

        string summary = changes.Count > 0 ? string.Join(" • ", changes) : "Изменений не внесено.";
        await RenderDevDashboardAsync("users", isUpdate: true, notice: $"✅ **Обновлены привилегии <@{userId}> (Сервер `{guildId}`):**\n{summary}");
    }
}
