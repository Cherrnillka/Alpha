using AlphaBot.Services;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:status_trust")]
    public async Task OnStatusOrTrustModalAsync(StaffStatusOrTrustModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var caller = (SocketGuildUser)Context.User;
        ulong targetId = string.IsNullOrWhiteSpace(modal.UserId) ? Context.User.Id : ParseDiscordId(modal.UserId);
        string val = modal.Value.Trim();

        if (val.StartsWith("доверие", StringComparison.OrdinalIgnoreCase))
        {
            if (!ForumApplicationService.IsAnketologOrAdmin(caller, cfg))
            {
                await RenderStaffTabAsync("cards", isUpdate: true, notice: "❌ Выдавать и снимать статус Доверенного игрока могут только Анкетологи и Администраторы!");
                return;
            }

            if (targetId == caller.Id && !caller.GuildPermissions.Administrator)
            {
                await RenderStaffTabAsync("cards", isUpdate: true, notice: "❌ Вы не можете выдать статус Доверенного самому себе.");
                return;
            }

            bool trusted = !val.Contains("нет", StringComparison.OrdinalIgnoreCase) && !val.Contains("0");
            await nrpRepo.SetTrustAsync(guildId, targetId, trusted);

            if (cfg.Roles.RpTrusted != 0 && Context.Guild.GetRole(cfg.Roles.RpTrusted) is SocketRole trustedRole &&
                Context.Guild.GetUser(targetId) is SocketGuildUser targetMember)
            {
                if (trusted && !targetMember.Roles.Contains(trustedRole))
                {
                    try { await targetMember.AddRoleAsync(trustedRole); } catch { /* Ignore */ }
                }
                else if (!trusted && targetMember.Roles.Contains(trustedRole))
                {
                    try { await targetMember.RemoveRoleAsync(trustedRole); } catch { /* Ignore */ }
                }
            }

            await RenderStaffTabAsync("cards", isUpdate: true, notice: $"✅ Статус Доверенного для <@{targetId}> изменён на: **{(trusted ? "Выдан (Доверие: Да)" : "Снят (Доверие: Нет)")}**.");
            return;
        }

        if (targetId != caller.Id && !caller.GuildPermissions.Administrator)
        {
            await RenderStaffTabAsync("cards", isUpdate: true, notice: "❌ Вы можете менять рабочий статус только для своей собственной карточки стаффа.");
            return;
        }

        string? old = await staffRepo.UpdateStatusAsync(guildId, targetId, val);
        if (old is null)
        {
            await RenderStaffTabAsync("cards", isUpdate: true, notice: $"❌ Пользователь <@{targetId}> не найден в списке Персонала.");
            return;
        }

        await RenderStaffTabAsync("cards", isUpdate: true, notice: $"🔄 Статус сотрудника <@{targetId}> изменён: `{old}` ➡️ **`{val}`**.");
    }
}
