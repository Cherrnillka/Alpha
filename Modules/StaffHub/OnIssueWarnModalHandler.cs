using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:warn_add")]
    public async Task OnIssueWarnModalAsync(IssueWarnModal modal)
    {
        if (!((SocketGuildUser)Context.User).GuildPermissions.BanMembers)
        {
            await RenderStaffTabAsync("moderation", isUpdate: true, notice: "❌ Недостаточно прав для выдачи варна.");
            return;
        }

        ulong guildId = Context.Guild.Id;
        ulong targetId = ParseDiscordId(modal.UserId);
        if (targetId == 0 || !int.TryParse(modal.Grade, out int grade) || grade < 1)
        {
            await RenderStaffTabAsync("moderation", isUpdate: true, notice: "❌ Проверьте корректность ID и баллов варна (минимум 1).");
            return;
        }

        var target = Context.Guild.GetUser(targetId);
        int warnId = await modRepo.AddWarnAsync(guildId, targetId, grade, modal.Reason.Trim());
        var allWarns = await modRepo.GetUserWarnsAsync(guildId, targetId);
        int totalGrade = allWarns.Sum(w => w.Grade);

        if (target is not null)
            await logs.LogWarnAsync(guildId, Context.User, target, grade, modal.Reason.Trim());

        string banNote = string.Empty;
        if (totalGrade >= 3 && target is not null)
        {
            banNote = " • 🔨 Превышен лимит баллов (3/3): пользователь забанен.";
            try
            {
                var banDmContainer = new ContainerBuilder()
                    .WithAccentColor(Color.Red)
                    .WithTextDisplay($"## 🔨 Блокировка на сервере {Context.Guild.Name}\nВы были забанены по достижении лимита баллов предупреждений (`3/3`).\n• **Причина последнего предупреждения:** {modal.Reason.Trim()}");
                await ((IUser)target).SendMessageAsync(text: null, components: new ComponentBuilderV2().WithContainer(banDmContainer).Build());
            }
            catch
            {
                // Ignore if DM closed
            }
            await logs.LogBanAsync(guildId, target);
            await Context.Guild.AddBanAsync(target, reason: modal.Reason.Trim());
        }

        string notice = $"⚠️ **Выдано предупреждение №{warnId}** пользователю <@{targetId}> (`{totalGrade}/3` балл., вес `{grade}`): {modal.Reason.Trim()}{banNote}";
        await RenderStaffTabAsync("moderation", isUpdate: true, notice: notice);
    }
}
