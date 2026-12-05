using AlphaBot.Modules.Tickets;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:ticket_add_user")]
    public async Task OnStaffTicketAddUserModalAsync(TicketMemberTargetModal modal)
    {
        var (ticket, chan) = await ResolveTargetTicketAsync();
        if (ticket is null || chan is null)
        {
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ Активный тикет не найден.");
            return;
        }

        ulong targetId = ParseDiscordId(modal.UserId);
        var targetMember = Context.Guild.GetUser(targetId);
        if (targetId == 0 || targetMember is null)
        {
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ Пользователь с таким ID не найден на сервере.");
            return;
        }

        var perms = new OverwritePermissions(
            viewChannel: PermValue.Allow,
            sendMessages: PermValue.Allow,
            readMessageHistory: PermValue.Allow,
            attachFiles: PermValue.Allow,
            embedLinks: PermValue.Allow);

        await chan.AddPermissionOverwriteAsync(targetMember, perms);
        await ticketService.RefreshTicketCardInChannelAsync(chan, ticket, $"В тикет добавлен участник {targetMember.Mention}.");
        await RenderStaffTabAsync("tickets", isUpdate: true, notice: $"✅ Пользователь {targetMember.Mention} добавлен в Тикет #{ticket.Id}!");
    }

    [ModalInteraction("modal_staff:ticket_remove_user")]
    public async Task OnStaffTicketRemoveUserModalAsync(TicketMemberTargetModal modal)
    {
        var (ticket, chan) = await ResolveTargetTicketAsync();
        if (ticket is null || chan is null)
        {
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ Активный тикет не найден.");
            return;
        }

        ulong targetId = ParseDiscordId(modal.UserId);
        var targetMember = Context.Guild.GetUser(targetId);
        if (targetId == 0 || targetMember is null)
        {
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ Пользователь с таким ID не найден на сервере.");
            return;
        }

        if (targetId == ticket.CreatorId)
        {
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ Нельзя удалить автора тикета из его собственного обращения.");
            return;
        }

        await chan.RemovePermissionOverwriteAsync(targetMember);
        await ticketService.RefreshTicketCardInChannelAsync(chan, ticket, $"Участник {targetMember.Mention} убран из тикета.");
        await RenderStaffTabAsync("tickets", isUpdate: true, notice: $"👢 Пользователь {targetMember.Mention} убран из Тикета #{ticket.Id}.");
    }

    [ModalInteraction("modal_staff:ticket_status_rename")]
    public async Task OnStaffTicketStatusRenameModalAsync(TicketStatusRenameModal modal)
    {
        var (ticket, chan) = await ResolveTargetTicketAsync();
        if (ticket is null || chan is null)
        {
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ Активный тикет не найден.");
            return;
        }

        var changes = new List<string>();
        if (!string.IsNullOrWhiteSpace(modal.Status))
        {
            ticket.Status = modal.Status.Trim();
            await ticketRepo.UpdateStatusAsync(Context.Guild.Id, ticket.Id, ticket.Status);
            changes.Add($"Статус: `{ticket.Status}`");
        }

        if (!string.IsNullOrWhiteSpace(modal.ChannelName))
        {
            string newName = modal.ChannelName.Trim();
            await chan.ModifyAsync(p => p.Name = newName);
            changes.Add($"Канал: `{newName}`");
        }

        if (changes.Count == 0)
        {
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: "ℹ️ Вы не указали ни нового статуса, ни нового названия канала.");
            return;
        }

        string summary = string.Join(" • ", changes);
        await ticketService.RefreshTicketCardInChannelAsync(chan, ticket, $"Обновлено Мастером {Context.User.Mention}: {summary}");
        await RenderStaffTabAsync("tickets", isUpdate: true, notice: $"✅ Тикет #{ticket.Id} обновлён ({summary})!");
    }

    [ModalInteraction("modal_staff:ticket_close")]
    public async Task OnStaffTicketCloseModalAsync(CloseTicketModal modal)
    {
        await DeferMenuUpdateAsync();
        var (ticket, chan) = await ResolveTargetTicketAsync();
        if (chan is null && Context.Channel is SocketTextChannel currTextChan && currTextChan.CategoryId == settings.GetGuildConfig(Context.Guild.Id).Categories.MasterTickets)
        {
            chan = currTextChan;
        }

        if (chan is null)
        {
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ Канал тикета не найден.");
            return;
        }

        int closedId = ticket?.Id ?? 0;
        bool closingCurrentChannel = chan.Id == Context.Channel.Id;

        if (!closingCurrentChannel)
        {
            SelectedTicketChannelId.TryRemove((Context.Guild.Id, Context.User.Id), out _);
            await ticketService.CloseTicketChannelAsync(chan, ticket, Context.User, modal.Resolution);
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: $"🔒 Тикет #{closedId} успешно закрыт и залогирован!");
        }
        else
        {
            await RenderStaffTabAsync("tickets", isUpdate: true, notice: $"🔒 Тикет #{closedId} закрывается. Этот канал удалится через 5 секунд...");
            await ticketService.CloseTicketChannelAsync(chan, ticket, Context.User, modal.Resolution);
        }
    }
}
