using AlphaBot.Services;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:anketa_approve")]
    public async Task OnApproveAnketaModalAsync(ApproveForumCharacterModal modal)
    {
        await DeferMenuUpdateAsync();

        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var caller = (SocketGuildUser)Context.User;
        bool isAnketolog = ForumApplicationService.IsAnketologOrAdmin(caller, cfg);
        var callerAcc = await nrpRepo.GetAccountAsync(guildId, caller.Id);
        bool isTrusted = callerAcc.Dover == 1 || (cfg.Roles.RpTrusted != 0 && caller.Roles.Any(r => r.Id == cfg.Roles.RpTrusted));

        if (!isAnketolog && !isTrusted)
        {
            await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ У вас нет прав Анкетолога или статуса Доверенного игрока.");
            return;
        }

        var forum = forumAppService.GetConfiguredForum(Context.Guild);
        if (forum is null)
        {
            await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Форум анкет не настроен.");
            return;
        }

        var (pId, _, _) = await forumAppService.EnsureForumStatusTagsAsync(forum);
        var targetThread = ResolveTargetAnketaThread(forum, pId, isAnketolog);
        if (targetThread is null)
        {
            await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Не найдена выбранная ветка анкеты.");
            return;
        }

        ulong threadOwnerId = GetThreadOwnerId(targetThread);

        if (!isAnketolog)
        {
            if (threadOwnerId != caller.Id)
            {
                await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Доверенный игрок может зарегистрировать только свою собственную анкету в форуме!");
                return;
            }
            if (!targetThread.AppliedTags.Contains(pId))
            {
                await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Эту анкету нельзя принять самостоятельно, так как она не находится в статусе «На проверке».");
                return;
            }
        }

        ulong applicantId = (!isAnketolog || string.IsNullOrWhiteSpace(modal.OwnerId))
            ? threadOwnerId
            : ParseDiscordId(modal.OwnerId);

        if (applicantId == 0)
        {
            await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Не удалось определить автора ветки. Укажите Discord ID владельца в модальном окне.");
            return;
        }

        var (_, msg) = await forumAppService.ApproveForumApplicationAsync(
            targetThread,
            forum,
            caller,
            applicantId,
            modal.CharName,
            modal.CharAu,
            modal.Comment);

        await RenderStaffTabAsync("ankets", isUpdate: true, notice: msg);
    }

    [ModalInteraction("modal_staff:anketa_reject")]
    public async Task OnRejectAnketaModalAsync(RejectForumCharacterModal modal)
    {
        await DeferMenuUpdateAsync();

        var cfg = settings.GetGuildConfig(Context.Guild.Id);
        var caller = (SocketGuildUser)Context.User;
        if (!ForumApplicationService.IsAnketologOrAdmin(caller, cfg))
        {
            await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ У вас нет прав Анкетолога для отклонения анкет.");
            return;
        }

        var forum = forumAppService.GetConfiguredForum(Context.Guild);
        if (forum is null)
        {
            await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Форум анкет не настроен.");
            return;
        }

        var (pId, _, _) = await forumAppService.EnsureForumStatusTagsAsync(forum);
        var targetThread = ResolveTargetAnketaThread(forum, pId, isAnketolog: true);
        if (targetThread is null)
        {
            await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Не найдена выбранная ветка анкеты.");
            return;
        }

        ulong applicantId = GetThreadOwnerId(targetThread);
        bool lockThread = modal.LockThread.Trim().Equals("да", StringComparison.OrdinalIgnoreCase);

        string msg = await forumAppService.RejectForumApplicationAsync(
            targetThread,
            forum,
            caller,
            applicantId,
            modal.Reason,
            lockThread);

        await RenderStaffTabAsync("ankets", isUpdate: true, notice: msg);
    }
}
