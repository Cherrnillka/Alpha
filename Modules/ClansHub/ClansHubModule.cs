using System.Globalization;
using System.Text.RegularExpressions;
using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.ClansHub;

[RequireContext(ContextType.Guild)]
public sealed partial class ClansHubModule(
    ClanRepository clanRepo,
    NrpRepository nrpRepo,
    SettingsManager settings) : InteractionModuleBase<SocketInteractionContext>
{
    private static readonly string[] ClanLevelDescriptions =
    [
        "**Уровень 1 (Базовый):** собственная роль, `+25%` к доходу НРП валюты",
        "**Уровень 2 (Улучшенный):** значок роли, `+50%` к доходу НРП валюты",
        "**Уровень 3 (Доработанный):** снятие лимита символов на Личность в анкете, `+100%` к доходу",
        "**Уровень 4 (Совершенный):** иммунитет к РП-блоку при снятии с персонажа, `+150%` к доходу",
        "**Уровень 5 (Завершённый):** `+1` дополнительный слот персонажа для РП, `+250%` к доходу"
    ];

    private static ulong ParseDiscordId(string raw)
    {
        string digits = new(raw.Where(char.IsDigit).ToArray());
        return ulong.TryParse(digits, out ulong id) ? id : 0;
    }

    private static uint ParseColor(string raw)
    {
        string clean = raw.Trim().TrimStart('#');
        if (uint.TryParse(clean, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint hex) && hex <= 0xFFFFFF)
            return hex;
        if (uint.TryParse(clean, out uint dec) && dec <= 0xFFFFFF)
            return dec;
        return 0xAF69EF;
    }

    private async Task ApplyMenuResponseAsync(MessageComponent components, bool isUpdate)
    {
        if (Context.Interaction.HasResponded)
        {
            await ModifyOriginalResponseAsync(msg =>
            {
                msg.Components = components;
                msg.Embed = null;
            });
        }
        else if (isUpdate && Context.Interaction is SocketMessageComponent comp)
        {
            await comp.UpdateAsync(msg =>
            {
                msg.Components = components;
                msg.Embed = null;
            });
        }
        else if (isUpdate && Context.Interaction is SocketModal modal && modal.Message is not null)
        {
            await modal.UpdateAsync(msg =>
            {
                msg.Components = components;
                msg.Embed = null;
            });
        }
        else
        {
            await RespondAsync(components: components, ephemeral: true);
        }
    }

    private Task DeferMenuUpdateAsync() => DeferAsync(ephemeral: true);

    [SlashCommand("клан", "Интерактивный центр кланов (просмотр, создание, прокачка, участники) на Components V2.")]
    public async Task OpenClanHubAsync([Summary("роль_клана", "Посмотреть информацию о чужом клане")] SocketRole? role = null)
    {
        await RenderClanDashboardAsync(role?.Id, isUpdate: false);
    }

    [ComponentInteraction("clan_tab:*")]
    public async Task SwitchClanViewAsync(string view)
    {
        await RenderClanDashboardAsync(null, isUpdate: true, forceSystemOverview: view == "rules");
    }

    private async Task RenderClanDashboardAsync(ulong? explicitRoleId, bool isUpdate, bool forceSystemOverview = false, string? notice = null)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var color = cfg.GetColorForUser(Context.User.Id);
        string coin = cfg.Emoji.Coin;

        var container = new ContainerBuilder().WithAccentColor(color);
        if (!string.IsNullOrWhiteSpace(notice))
        {
            container.WithTextDisplay($"> 🔔 **{notice}**")
                     .WithSeparator(SeparatorSpacingSize.Small, isDivider: true);
        }

        var myAcc = await nrpRepo.GetAccountAsync(guildId, Context.User.Id);
        ulong? targetRoleId = explicitRoleId ?? myAcc.ClanRole;
        var clan = targetRoleId.HasValue ? await clanRepo.GetByRoleAsync(guildId, targetRoleId.Value) : null;

        if (clan is null || forceSystemOverview)
        {
            var allClans = await clanRepo.GetAllAsync(guildId);
            string topClans = allClans.Count > 0
                ? string.Join("\n", allClans.OrderByDescending(c => c.Level).Take(8).Select(c =>
                    $"• <@&{c.Role}> (Ур. `{c.Level + 1}/5`) — Овнер: <@{c.Owner}>"))
                : "• На сервере пока не создано ни одного клана.";

            container.WithTextDisplay(
                $"## 🏰 Система Кланов Сервера\n" +
                $"Клан объединяет игроков под общей цветной ролью и даёт постоянный множитель к заработку НРП валюты (**стоимость создания — 2 500 {coin}**).\n\n" +
                "### 📈 Уровни прокачки клана:\n" +
                $"1. {ClanLevelDescriptions[0]}\n" +
                $"2. {ClanLevelDescriptions[1]} — **5 000 {coin}**\n" +
                $"3. {ClanLevelDescriptions[2]} — **10 000 {coin}**\n" +
                $"4. {ClanLevelDescriptions[3]} — **25 000 {coin}**\n" +
                $"5. {ClanLevelDescriptions[4]} — **50 000 {coin}**\n\n" +
                $"### 🛡️ Активные кланы сервера ({allClans.Count}):\n{topClans}");

            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder($"Создать клан (2500)", "clan_act:create", ButtonStyle.Success, emote: new Emoji("🏰")),
                    new ButtonBuilder("Мой клан", "clan_tab:my", ButtonStyle.Primary, emote: new Emoji("🛡️"))
                ]);
        }
        else
        {
            var members = clan.Party
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Distinct()
                .Select(id => $"<@{id}>")
                .ToList();

            int lvlIdx = Math.Clamp(clan.Level, 0, ClanLevelDescriptions.Length - 1);
            double? nextCost = clan.Level switch
            {
                0 => 5000,
                1 => 10000,
                2 => 25000,
                3 => 50000,
                _ => null
            };

            string upgradeLine = nextCost.HasValue
                ? $"Доступно улучшение до уровня `{clan.Level + 2}` за **{nextCost.Value} {coin}**"
                : "Максимальный 5-й уровень достигнут! 🌟";

            container.WithTextDisplay(
                $"## 🛡️ Клан: <@&{clan.Role}>\n" +
                $"• **Основатель:** <@{clan.Owner}>\n" +
                $"• **Текущий статус:** {ClanLevelDescriptions[lvlIdx]}\n" +
                $"• **Прокачка:** {upgradeLine}\n\n" +
                $"### 📜 Описание клана:\n{clan.Description}\n\n" +
                $"### 👥 Состав клана ({members.Count}):\n{string.Join(", ", members)}");

            bool isOwner = clan.Owner == Context.User.Id;
            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true);

            if (isOwner)
            {
                container.WithActionRow([
                    new ButtonBuilder("Улучшить уровень", "clan_act:upgrade", ButtonStyle.Success, emote: new Emoji("⬆️"), isDisabled: !nextCost.HasValue),
                    new ButtonBuilder("Изменить название/цвет", "clan_act:edit", ButtonStyle.Primary, emote: new Emoji("🎨")),
                    new ButtonBuilder("Пригласить игрока", "clan_act:invite", ButtonStyle.Secondary, emote: new Emoji("✉️")),
                    new ButtonBuilder("Исключить игрока", "clan_act:kick", ButtonStyle.Secondary, emote: new Emoji("👢")),
                    new ButtonBuilder("Удалить клан (+2500)", "clan_act:delete", ButtonStyle.Danger, emote: new Emoji("🗑️"))
                ]);
            }
            else
            {
                container.WithActionRow([
                    new ButtonBuilder("Покинуть клан", "clan_act:quit", ButtonStyle.Danger, emote: new Emoji("🚪")),
                    new ButtonBuilder("Общая справка о кланах", "clan_tab:rules", ButtonStyle.Secondary, emote: new Emoji("📖"))
                ]);
            }
        }

        var components = new ComponentBuilderV2().WithContainer(container).Build();
        await ApplyMenuResponseAsync(components, isUpdate);
    }

    [ComponentInteraction("clan_act:*")]
    public async Task OnClanActionButtonAsync(string action)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);

        switch (action)
        {
            case "create":
                await RespondWithModalAsync<CreateOrUpdateClanModal>("modal_clan:create");
                break;
            case "edit":
                await RespondWithModalAsync<CreateOrUpdateClanModal>("modal_clan:edit");
                break;
            case "invite":
                await RespondWithModalAsync<ClanMemberTargetModal>("modal_clan:invite");
                break;
            case "kick":
                await RespondWithModalAsync<ClanMemberTargetModal>("modal_clan:kick");
                break;
            case "upgrade":
            {
                var clan = await clanRepo.GetByOwnerAsync(guildId, Context.User.Id);
                if (clan is null)
                {
                    await RenderClanDashboardAsync(null, isUpdate: true, notice: "Вы не являетесь владельцем клана!");
                    return;
                }
                double? price = clan.Level switch { 0 => 5000, 1 => 10000, 2 => 25000, 3 => 50000, _ => null };
                if (price is null)
                {
                    await RenderClanDashboardAsync(null, isUpdate: true, notice: "Ваш клан уже максимального уровня!");
                    return;
                }
                var acc = await nrpRepo.GetAccountAsync(guildId, Context.User.Id);
                if (acc.Money < price.Value)
                {
                    await RenderClanDashboardAsync(null, isUpdate: true, notice: $"Не хватает {Math.Round(price.Value - acc.Money, 2)} {cfg.Emoji.Coin} для улучшения!");
                    return;
                }
                await clanRepo.UpgradeLevelAsync(guildId, Context.User.Id, clan.Level + 1, price.Value);
                await RenderClanDashboardAsync(null, isUpdate: true, notice: $"Клан успешно улучшен до уровня {clan.Level + 2}!");
                break;
            }
            case "delete":
            {
                var clan = await clanRepo.GetByOwnerAsync(guildId, Context.User.Id);
                if (clan is null)
                {
                    await RenderClanDashboardAsync(null, isUpdate: true, notice: "Вы не владеете кланом!");
                    return;
                }
                await clanRepo.DeleteAsync(guildId, Context.User.Id, clan.Role);
                var role = Context.Guild.GetRole(clan.Role);
                if (role is not null) await role.DeleteAsync();
                await RenderClanDashboardAsync(null, isUpdate: true, forceSystemOverview: true, notice: $"Ваш клан удалён, возвращено 2 500 {cfg.Emoji.Coin}.");
                break;
            }
            case "quit":
            {
                var owned = await clanRepo.GetByOwnerAsync(guildId, Context.User.Id);
                if (owned is not null)
                {
                    await RenderClanDashboardAsync(null, isUpdate: true, notice: "Владелец не может выйти из клана — используйте кнопку удаления клана.");
                    return;
                }
                var myAcc = await nrpRepo.GetAccountAsync(guildId, Context.User.Id);
                if (!myAcc.ClanRole.HasValue)
                {
                    await RenderClanDashboardAsync(null, isUpdate: true, forceSystemOverview: true, notice: "Вы не состоите в клане.");
                    return;
                }
                ulong roleId = myAcc.ClanRole.Value;
                var clan = await clanRepo.GetByRoleAsync(guildId, roleId);
                if (clan is not null)
                {
                    string newParty = clan.Party.Replace($"{Context.User.Id},", "");
                    await clanRepo.RemoveMemberAsync(guildId, roleId, Context.User.Id, newParty);
                }
                var role = Context.Guild.GetRole(roleId);
                if (role is not null && Context.User is SocketGuildUser member)
                    await member.RemoveRoleAsync(role);

                await RenderClanDashboardAsync(null, isUpdate: true, forceSystemOverview: true, notice: "Вы покинули клан.");
                break;
            }
        }
    }

    [ComponentInteraction("clan_accept:*:*:*")]
    public async Task AcceptClanInviteAsync(ulong ownerId, ulong invitedUserId, ulong clanRoleId)
    {
        if (Context.User.Id != invitedUserId)
        {
            return;
        }

        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var myAcc = await nrpRepo.GetAccountAsync(guildId, invitedUserId);

        if (myAcc.ClanRole.HasValue)
        {
            var errContainer = new ContainerBuilder()
                .WithAccentColor(Color.Red)
                .WithTextDisplay($"## ❌ Приглашение недействительно\n<@{invitedUserId}> уже состоит в клане.");
            await ((SocketMessageComponent)Context.Interaction).UpdateAsync(m =>
            {
                m.Components = new ComponentBuilderV2().WithContainer(errContainer).Build();
                m.Embed = null;
            });
            return;
        }

        var targetClan = await clanRepo.GetByOwnerAsync(guildId, ownerId);
        if (targetClan is null)
        {
            var errContainer = new ContainerBuilder()
                .WithAccentColor(Color.Red)
                .WithTextDisplay("## ❌ Клан больше не существует.");
            await ((SocketMessageComponent)Context.Interaction).UpdateAsync(m =>
            {
                m.Components = new ComponentBuilderV2().WithContainer(errContainer).Build();
                m.Embed = null;
            });
            return;
        }

        string newParty = $"{targetClan.Party}{invitedUserId},";
        await clanRepo.AddMemberAsync(guildId, ownerId, invitedUserId, clanRoleId, newParty);

        var role = Context.Guild.GetRole(clanRoleId);
        if (role is not null && Context.User is SocketGuildUser member)
            await member.AddRoleAsync(role);

        var okContainer = new ContainerBuilder()
            .WithAccentColor(cfg.GetColorForUser(invitedUserId))
            .WithTextDisplay($"## 🎉 <@{invitedUserId}> вступил в клан <@&{clanRoleId}>!");

        await ((SocketMessageComponent)Context.Interaction).UpdateAsync(m =>
        {
            m.Components = new ComponentBuilderV2().WithContainer(okContainer).Build();
            m.Embed = null;
        });
    }
}
