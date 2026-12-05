using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:warn_view_del")]
    public async Task OnRemoveOrViewWarnModalAsync(RemoveOrViewWarnModal modal)
    {
        ulong guildId = Context.Guild.Id;
        ulong targetId = ParseDiscordId(modal.UserId);
        if (targetId == 0)
        {
            await RenderStaffTabAsync("moderation", isUpdate: true, notice: "❌ Укажите корректный ID пользователя.");
            return;
        }

        if (string.IsNullOrWhiteSpace(modal.WarnId))
        {
            var warns = await modRepo.GetUserWarnsAsync(guildId, targetId);
            if (warns.Count == 0)
            {
                await RenderStaffTabAsync("moderation", isUpdate: true, notice: $"✅ У пользователя <@{targetId}> нет активных варнов (`0/3`).");
                return;
            }
            int sum = warns.Sum(w => w.Grade);
            string list = string.Join("\n", warns.Select(w => $"• **№{w.Id}** (`{w.Grade}` балл.) — {w.Reason}"));
            await RenderStaffTabAsync("moderation", isUpdate: true, notice: $"📋 **Варны <@{targetId}> (`{sum}/3`):**\n{list}");
            return;
        }

        if (!((SocketGuildUser)Context.User).GuildPermissions.BanMembers || !int.TryParse(modal.WarnId, out int warnId))
        {
            await RenderStaffTabAsync("moderation", isUpdate: true, notice: "❌ Для удаления варна нужны права модератора и корректный номер варна.");
            return;
        }

        var removed = await modRepo.RemoveWarnAsync(guildId, targetId, warnId);
        if (removed is null)
        {
            await RenderStaffTabAsync("moderation", isUpdate: true, notice: $"❌ Варн №{warnId} у пользователя <@{targetId}> не найден.");
            return;
        }

        var targetUser = Context.Client.GetUser(targetId);
        if (targetUser is not null)
            await logs.LogDeleteWarnAsync(guildId, Context.User, targetUser, removed.Grade, removed.Reason);

        await RenderStaffTabAsync("moderation", isUpdate: true, notice: $"🗑️ Варн **№{warnId}** (`{removed.Grade}` балл.) пользователя <@{targetId}> успешно удалён!");
    }
}
