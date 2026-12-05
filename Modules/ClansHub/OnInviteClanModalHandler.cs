using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.ClansHub;

public sealed partial class ClansHubModule
{
    [ModalInteraction("modal_clan:invite")]
    public async Task OnInviteClanModalAsync(ClanMemberTargetModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        ulong targetId = ParseDiscordId(modal.UserId);
        if (targetId == 0 || targetId == Context.User.Id)
        {
            await RenderClanDashboardAsync(null, isUpdate: true, notice: "❌ Укажите корректный ID игрока.");
            return;
        }

        var clan = await clanRepo.GetByOwnerAsync(guildId, Context.User.Id);
        if (clan is null)
        {
            await RenderClanDashboardAsync(null, isUpdate: true, forceSystemOverview: true, notice: "❌ Вы не являетесь владельцем клана.");
            return;
        }

        var targetAcc = await nrpRepo.GetAccountAsync(guildId, targetId);
        if (targetAcc.ClanRole.HasValue)
        {
            await RenderClanDashboardAsync(clan.Role, isUpdate: true, notice: "❌ Этот игрок уже состоит в клане!");
            return;
        }

        var inviteContainer = new ContainerBuilder()
            .WithAccentColor(cfg.GetColorForUser(Context.User.Id))
            .WithTextDisplay($"## ✉️ Приглашение в клан <@&{clan.Role}>\n<@{targetId}>, пользователь {Context.User.Mention} приглашает вас вступить в клан!")
            .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithActionRow([
                new ButtonBuilder("Принять приглашение", $"clan_accept:{Context.User.Id}:{targetId}:{clan.Role}", ButtonStyle.Success, emote: new Emoji("✅"))
            ]);

        await Context.Channel.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(inviteContainer).Build());
        await RenderClanDashboardAsync(clan.Role, isUpdate: true, notice: $"✉️ Приглашение в клан отправлено игроку <@{targetId}> в этот канал!");
    }
}
