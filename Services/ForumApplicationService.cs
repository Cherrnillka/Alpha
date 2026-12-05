using System.Text;
using System.Text.RegularExpressions;
using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.Services;

public enum ForumApplicationStatus
{
    Pending,
    Approved,
    Rejected
}

public sealed class ForumApplicationService(
    DiscordSocketClient client,
    SettingsManager settings,
    NrpRepository nrpRepo,
    CharacterRepository characterRepo,
    ClanRepository clanRepo,
    LoggingService logs)
{
    public const string TagPendingName = "На проверке";
    public const string TagApprovedName = "Принято";
    public const string TagRejectedName = "Отклонено";

    public static bool IsAnketologOrAdmin(SocketGuildUser user, GuildProfileConfig cfg)
    {
        if (user.GuildPermissions.Administrator || user.GuildPermissions.ManageRoles || user.GuildPermissions.ManageChannels)
            return true;

        ulong[] allowedRoles = [cfg.Roles.Anketolog, cfg.Roles.Staff];
        return user.Roles.Any(r => r.Id != 0 && allowedRoles.Contains(r.Id));
    }

    public async Task<bool> IsTrustedUserAsync(SocketGuildUser user, GuildProfileConfig cfg)
    {
        if (cfg.Roles.RpTrusted != 0 && user.Roles.Any(r => r.Id == cfg.Roles.RpTrusted))
            return true;

        var acc = await nrpRepo.GetAccountAsync(user.Guild.Id, user.Id);
        return acc.Dover == 1;
    }

    public SocketForumChannel? GetConfiguredForum(SocketGuild guild)
    {
        var cfg = settings.GetGuildConfig(guild.Id);
        if (cfg.Channels.RpProfile == 0) return null;
        return guild.GetForumChannel(cfg.Channels.RpProfile);
    }

    public bool IsApplicationThread(SocketChannel channel, out SocketThreadChannel? thread, out SocketForumChannel? forum)
    {
        thread = channel as SocketThreadChannel;
        forum = null;
        if (thread?.ParentChannel is not SocketForumChannel parentForum)
            return false;

        var cfg = settings.GetGuildConfig(parentForum.Guild.Id);
        if (cfg.Channels.RpProfile == 0 || parentForum.Id != cfg.Channels.RpProfile)
            return false;

        forum = parentForum;
        return true;
    }

    public async Task<(ulong PendingId, ulong ApprovedId, ulong RejectedId)> EnsureForumStatusTagsAsync(SocketForumChannel forum)
    {
        static ForumTag? FindTag(IEnumerable<ForumTag> tags, string targetName) =>
            tags.FirstOrDefault(t => t.Name.Trim().Equals(targetName, StringComparison.OrdinalIgnoreCase));

        var pTag = FindTag(forum.Tags, TagPendingName);
        var aTag = FindTag(forum.Tags, TagApprovedName);
        var rTag = FindTag(forum.Tags, TagRejectedName);

        if (pTag.HasValue && pTag.Value.Id != 0 &&
            aTag.HasValue && aTag.Value.Id != 0 &&
            rTag.HasValue && rTag.Value.Id != 0)
        {
            return (pTag.Value.Id, aTag.Value.Id, rTag.Value.Id);
        }

        var updatedTags = forum.Tags
            .Select(t => (IForumTag)new ForumTagBuilder()
                .WithId(t.Id)
                .WithName(t.Name)
                .WithEmoji(t.Emoji)
                .WithModerated(t.IsModerated)
                .Build())
            .ToList();

        if (!pTag.HasValue || pTag.Value.Id == 0)
        {
            updatedTags.Add(new ForumTagBuilder()
                .WithName(TagPendingName)
                .WithEmoji(new Emoji("⏳"))
                .WithModerated(true)
                .Build());
        }

        if (!aTag.HasValue || aTag.Value.Id == 0)
        {
            updatedTags.Add(new ForumTagBuilder()
                .WithName(TagApprovedName)
                .WithEmoji(new Emoji("✅"))
                .WithModerated(true)
                .Build());
        }

        if (!rTag.HasValue || rTag.Value.Id == 0)
        {
            updatedTags.Add(new ForumTagBuilder()
                .WithName(TagRejectedName)
                .WithEmoji(new Emoji("❌"))
                .WithModerated(true)
                .Build());
        }

        await forum.ModifyAsync(props => props.Tags = updatedTags);
        await Task.Delay(300);

        ulong pendingId = FindTag(forum.Tags, TagPendingName)?.Id ?? 0;
        ulong approvedId = FindTag(forum.Tags, TagApprovedName)?.Id ?? 0;
        ulong rejectedId = FindTag(forum.Tags, TagRejectedName)?.Id ?? 0;

        return (pendingId, approvedId, rejectedId);
    }

    public async Task ApplyStatusTagToThreadAsync(
        SocketThreadChannel thread,
        SocketForumChannel forum,
        ForumApplicationStatus status,
        string? newThreadName = null,
        bool? lockThread = null)
    {
        var (pendingId, approvedId, rejectedId) = await EnsureForumStatusTagsAsync(forum);
        ulong targetTagId = status switch
        {
            ForumApplicationStatus.Pending => pendingId,
            ForumApplicationStatus.Approved => approvedId,
            ForumApplicationStatus.Rejected => rejectedId,
            _ => pendingId
        };

        ulong[] statusTagIds = [pendingId, approvedId, rejectedId];

        var newTags = thread.AppliedTags
            .Where(id => !statusTagIds.Contains(id))
            .Take(4)
            .ToList();

        if (targetTagId != 0)
        {
            newTags.Add(targetTagId);
        }

        await thread.ModifyAsync((ThreadChannelProperties p) =>
        {
            if (newTags.Count > 0)
                p.AppliedTags = newTags;

            if (!string.IsNullOrWhiteSpace(newThreadName))
                p.Name = newThreadName.Trim();

            if (lockThread.HasValue)
                p.Locked = lockThread.Value;
        });
    }

    public async Task<(int UsedSlots, int MaxSlots, bool IsTrusted)> GetApplicantSlotMetricsAsync(ulong guildId, ulong userId)
    {
        var nrpAcc = await nrpRepo.GetAccountAsync(guildId, userId);
        var chars = await characterRepo.GetUserCharactersAsync(guildId, userId);

        int clanExtraSlots = 0;
        if (nrpAcc.ClanRole.HasValue)
        {
            var clan = await clanRepo.GetByRoleAsync(guildId, nrpAcc.ClanRole.Value);
            clanExtraSlots = clan?.MaxChar ?? 0;
        }

        var cfg = settings.GetGuildConfig(guildId);
        var guildUser = client.GetGuild(guildId)?.GetUser(userId);
        bool hasTrustedRole = cfg.Roles.RpTrusted != 0 && guildUser?.Roles.Any(r => r.Id == cfg.Roles.RpTrusted) == true;

        int maxSlots = Math.Max(1, nrpAcc.MaxChar) + clanExtraSlots;
        return (chars.Count, maxSlots, nrpAcc.Dover == 1 || hasTrustedRole);
    }

    public async Task HandleNewForumPostCreatedAsync(SocketThreadChannel thread)
    {
        if (!IsApplicationThread(thread, out _, out var forum) || forum is null)
            return;

        ulong guildId = thread.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        ulong applicantId = thread.Owner?.Id ?? ((IThreadChannel)thread).OwnerId;
        if (applicantId == 0 || applicantId == client.CurrentUser.Id)
            return;

        await ApplyStatusTagToThreadAsync(thread, forum, ForumApplicationStatus.Pending);

        var applicantMember = thread.Guild.GetUser(applicantId);
        if (applicantMember is not null && cfg.Roles.OnCheking != 0)
        {
            var checkingRole = thread.Guild.GetRole(cfg.Roles.OnCheking);
            if (checkingRole is not null && !applicantMember.Roles.Contains(checkingRole))
            {
                try { await applicantMember.AddRoleAsync(checkingRole); } catch { /* Ignore */ }
            }
        }
    }

    public async Task<(bool Success, string Message)> ApproveForumApplicationAsync(
        SocketThreadChannel thread,
        SocketForumChannel forum,
        SocketGuildUser reviewer,
        ulong applicantId,
        string rawCharName,
        string rawCharAu,
        string? comment)
    {
        ulong guildId = thread.Guild.Id;
        var guildCfg = settings.GetGuildConfig(guildId);
        string name = Regex.Replace(rawCharName.Trim(), @"['""]", "");
        string au = rawCharAu.Trim();

        var (usedSlots, maxSlots, _) = await GetApplicantSlotMetricsAsync(guildId, applicantId);
        if (usedSlots >= maxSlots)
        {
            return (false, $"❌ Все слоты персонажей игрока <@{applicantId}> (`{usedSlots} / {maxSlots}`) уже заняты!");
        }

        await characterRepo.RegisterAsync(guildId, applicantId, name, au, thread.Id, reviewer.Id);

        string approvedThreadTitle = $"Принято - {name} ({au})";
        if (approvedThreadTitle.Length > 95) approvedThreadTitle = approvedThreadTitle[..95];
        await ApplyStatusTagToThreadAsync(thread, forum, ForumApplicationStatus.Approved, newThreadName: approvedThreadTitle, lockThread: false);

        var targetMember = thread.Guild.GetUser(applicantId);
        if (targetMember is not null)
        {
            var rpRole = thread.Guild.GetRole(guildCfg.Roles.Roleplayer);
            if (rpRole is not null && !targetMember.Roles.Contains(rpRole))
            {
                try { await targetMember.AddRoleAsync(rpRole); } catch { /* Ignore */ }
            }

            var checkingRole = thread.Guild.GetRole(guildCfg.Roles.OnCheking);
            if (checkingRole is not null && targetMember.Roles.Contains(checkingRole))
            {
                try { await targetMember.RemoveRoleAsync(checkingRole); } catch { /* Ignore */ }
            }
        }

        string targetMention = targetMember?.Mention ?? $"<@{applicantId}>";
        var userColor = guildCfg.GetColorForUser(applicantId);

        string registeredText = guildCfg.IsPremium(applicantId)
            ? $"## • ─━━══── ⫷⫸ ──══─━━ •\n> {targetMention} — <#{thread.Id}>\n> **{name}** из *{au}*\n## • ─━━══── ⫷⫸ ──══─━━ •"
            : $"## 📜 Зарегистрирован персонаж\n• **Игрок:** {targetMention} — <#{thread.Id}>\n• **Персонаж:** **{name}** из *{au}*";

        if (guildCfg.Channels.RegisteredCharacter != 0 &&
            thread.Guild.GetTextChannel(guildCfg.Channels.RegisteredCharacter) is SocketTextChannel regChannel)
        {
            var regContainer = new ContainerBuilder()
                .WithAccentColor(userColor)
                .WithTextDisplay(registeredText);
            await regChannel.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(regContainer).Build());
        }

        if (guildCfg.Channels.RpGeneral != 0 &&
            thread.Guild.GetTextChannel(guildCfg.Channels.RpGeneral) is SocketTextChannel rpGeneral)
        {
            var links = guildCfg.Links;
            var sb = new StringBuilder();
            string arrivalPart = string.IsNullOrWhiteSpace(links.Arrival)
                ? $"прибывает на сервер **{thread.Guild.Name}**"
                : $"[прибывает]({links.Arrival})";
            sb.AppendLine($"## 🎭 [{name}] из [{au}] {arrivalPart}!");

            if (!string.IsNullOrWhiteSpace(links.WelcomeGuide1) || !string.IsNullOrWhiteSpace(links.WelcomeGuide2))
            {
                sb.AppendLine("Перед началом РП ознакомьтесь с:");
                if (!string.IsNullOrWhiteSpace(links.WelcomeGuide1)) sb.AppendLine($"• {links.WelcomeGuide1}");
                if (!string.IsNullOrWhiteSpace(links.WelcomeGuide2)) sb.AppendLine($"• {links.WelcomeGuide2}");
            }
            if (!string.IsNullOrWhiteSpace(links.Door)) sb.AppendLine($"||[Дверь]({links.Door})||");
            sb.Append($"> {targetMention}");

            var welcomeContainer = new ContainerBuilder()
                .WithAccentColor(userColor)
                .WithTextDisplay(sb.ToString());
            await rpGeneral.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(welcomeContainer).Build());
        }

        if (!string.IsNullOrWhiteSpace(comment))
        {
            var commentContainer = new ContainerBuilder()
                .WithAccentColor(new Color(0x57F287))
                .WithTextDisplay($"## ✅ Анкета одобрена ({reviewer.Mention})\n• **Персонаж:** **{name}** (*{au}*)\n> {comment.Trim()}");
            await thread.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(commentContainer).Build());
        }

        if (targetMember is not null)
        {
            await logs.LogRegistrationAsync(guildId, reviewer, targetMember, name, au);
        }

        return (true, $"✅ Анкета <#{thread.Id}> (<@{applicantId}>) одобрена! Персонаж **{name}** (*{au}*) зарегистрирован, установлен тег **«Принято»**.");
    }

    public async Task<string> RejectForumApplicationAsync(
        SocketThreadChannel thread,
        SocketForumChannel forum,
        SocketGuildUser reviewer,
        ulong applicantId,
        string reason,
        bool lockThread)
    {
        ulong guildId = thread.Guild.Id;
        var guildCfg = settings.GetGuildConfig(guildId);

        await ApplyStatusTagToThreadAsync(thread, forum, ForumApplicationStatus.Rejected, lockThread: lockThread);

        var targetMember = thread.Guild.GetUser(applicantId);
        if (targetMember is not null && guildCfg.Roles.OnCheking != 0)
        {
            var checkingRole = thread.Guild.GetRole(guildCfg.Roles.OnCheking);
            if (checkingRole is not null && targetMember.Roles.Contains(checkingRole))
            {
                try { await targetMember.RemoveRoleAsync(checkingRole); } catch { /* Ignore */ }
            }
        }

        if (!string.IsNullOrWhiteSpace(reason))
        {
            var rejectContainer = new ContainerBuilder()
                .WithAccentColor(new Color(0xED4245))
                .WithTextDisplay($"## ❌ Анкета отклонена Анкетологом {reviewer.Mention}\n> {reason.Trim()}");
            await thread.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(rejectContainer).Build());
        }

        return $"❌ Анкете <#{thread.Id}> (<@{applicantId}>) установлен тег **«Отклонено»**{(lockThread ? " (ветка закрыта)" : "")}.";
    }

    public async Task<string> SetPendingForumApplicationAsync(
        SocketThreadChannel thread,
        SocketForumChannel forum,
        SocketGuildUser reviewer,
        ulong applicantId)
    {
        ulong guildId = thread.Guild.Id;
        var guildCfg = settings.GetGuildConfig(guildId);

        await ApplyStatusTagToThreadAsync(thread, forum, ForumApplicationStatus.Pending, lockThread: false);

        var targetMember = thread.Guild.GetUser(applicantId);
        if (targetMember is not null && guildCfg.Roles.OnCheking != 0)
        {
            var checkingRole = thread.Guild.GetRole(guildCfg.Roles.OnCheking);
            if (checkingRole is not null && !targetMember.Roles.Contains(checkingRole))
            {
                try { await targetMember.AddRoleAsync(checkingRole); } catch { /* Ignore */ }
            }
        }

        return $"⏳ Анкете <#{thread.Id}> (<@{applicantId}>) установлен тег **«На проверке»**.";
    }
}
