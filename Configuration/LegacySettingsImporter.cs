using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AlphaBot.Configuration;

public static class LegacySettingsImporter
{
    private static readonly Regex NumberRegex = new(@"(?<!\d)\d{15,22}(?!\d)", RegexOptions.Compiled);
    private static readonly Regex UrlRegex = new(@"https?://[^\s)<>\]""']+", RegexOptions.Compiled);
    private static readonly Regex EmojiRegex = new(@"<a?:\w+:\d+>", RegexOptions.Compiled);

    private static readonly List<LegacySourceEntry> Sources = new()
    {
        new("Ids", "ReactionMessage", "Cogs/OnReaction.py", 13, 0, "6d039f0b764f"),
        new("Ids", "ReactionChannel", "Cogs/OnReaction.py", 14, 1, "f27ec23e9497"),
        new("Ids", "ReactionThread", "Cogs/OnReaction.py", 14, 2, "f27ec23e9497"),
        new("Ids", "BlockAlertRole1", "Cogs/OnRole.py", 21, 1, "f95b3f419e3d"),
        new("Ids", "BlockAlertRole2", "Cogs/OnRole.py", 21, 2, "f95b3f419e3d"),
        new("Ids", "BlockAlertChannel", "Cogs/OnRole.py", 21, 0, "f95b3f419e3d"),
        new("Ids", "DeveloperUser", "Commands/Development.py", 24, 0, "9e23acfff2e4"),
        new("Ids", "TagModeratorUser", "Commands/Fun.py", 53, 0, "4028b030e692"),
        new("Ids", "ValentineChannel", "Commands/Fun.py", 64, 0, "83742c40fc2a"),
        new("Ids", "CharacterIndexChannel", "HelpClasses/AnketologiNeNujni.py", 83, 0, "6fb6803768a9"),
        new("Ids", "KeywordSourceChannel", "HelpClasses/KeyWords.py", 9, 0, "568b2f6bcbb6"),
        new("Ids", "KeywordGameChannel", "HelpClasses/KeyWords.py", 29, 0, "7a9b93d7922e"),
        new("Ids", "SecondSlotRole", "HelpClasses/RpRating.py", 38, 1, "2f77d21a29f0"),
        new("Ids", "ThirdSlotRole", "HelpClasses/RpRating.py", 39, 1, "3d368cd16b6e"),
        new("Ids", "StaffStatisticsChannel", "HelpClasses/StaffStatistic.py", 26, 0, "3b5fd20b1433"),

        new("Links", "Arrival", "Commands/RpProfiles.py", 77, 0, "d136e2e92e96"),
        new("Links", "WelcomeGuide1", "Commands/RpProfiles.py", 79, 0, "85b9f696ffb4"),
        new("Links", "WelcomeGuide2", "Commands/RpProfiles.py", 80, 0, "85b9f696ffb4"),
        new("Links", "Door", "Commands/RpProfiles.py", 81, 0, "00cbc098fc14"),
        new("Links", "CrossoverRules", "HelpClasses/AnketologiNeNujni.py", 20, 0, "974426a8960b"),
        new("Links", "ProfileForm", "HelpClasses/AnketologiNeNujni.py", 26, 0, "291df45dd82c"),
        new("Links", "CrossoverDetails", "HelpClasses/AnketologiNeNujni.py", 80, 0, "c15245e06b2c"),
        new("Links", "TicketGuidelines", "HelpClasses/TicketSystem.py", 46, 0, "d7a774f45523"),

        new("Emoji", "Coin", "Commands/Clans.py", 67, 0, "dfdb3845aee1"),
        new("Emoji", "Denied", "Commands/Development.py", 25, 0, "b87f77d15e03")
    };

    public static BotSettings ImportFromLegacyFolder(string legacyBotFolder)
    {
        string legacyConfigPath = Path.Combine(legacyBotFolder, "Resources", "CONFIG.json");
        if (!File.Exists(legacyConfigPath))
        {
            throw new FileNotFoundException("Не найден старый Resources/CONFIG.json", legacyConfigPath);
        }

        string rawJson = File.ReadAllText(legacyConfigPath, Encoding.UTF8);
        var legacy = JsonSerializer.Deserialize<BotSettings>(rawJson) ?? new BotSettings();

        var profile = new GuildProfileConfig
        {
            GuildId = legacy.LegacyGuilds?.MainGuild.GuildId ?? 0,
            MainColorRaw = legacy.LegacyMainColor ?? 11495919,
            PremiumColorRaw = legacy.LegacyPremiumColor ?? 16767759,
            PremiumUsers = legacy.LegacyPremium ?? new List<ulong>(),
            Categories = legacy.LegacyGuilds?.MainGuild.Categories ?? new MainCategoriesConfig(),
            Channels = legacy.LegacyGuilds?.MainGuild.Channels ?? new MainChannelsConfig(),
            Roles = legacy.LegacyGuilds?.MainGuild.Roles ?? new MainRolesConfig(),
            StaffServer = legacy.LegacyGuilds?.DevGuild ?? new DevGuildConfig()
        };

        foreach (var entry in Sources)
        {
            string fullPath = Path.Combine(legacyBotFolder, entry.FilePath);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"Не найден исходный файл {entry.FilePath}", fullPath);
            }

            string[] lines = File.ReadAllLines(fullPath, Encoding.UTF8);
            string line = entry.LineNumber <= lines.Length ? lines[entry.LineNumber - 1] : string.Empty;

            string maskedUrl = UrlRegex.Replace(line, "URL");
            string masked = NumberRegex.Replace(maskedUrl, "#").Trim();
            string hashHex = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(masked))).ToLowerInvariant()[..12];

            if (hashHex != entry.Fingerprint)
            {
                throw new InvalidOperationException(
                    $"Другая версия {entry.FilePath} (строка {entry.LineNumber}). Заполните шаблон вручную.");
            }

            Regex pattern = entry.Group switch
            {
                "Ids" => NumberRegex,
                "Links" => UrlRegex,
                "Emoji" => EmojiRegex,
                _ => throw new InvalidOperationException($"Неизвестная группа {entry.Group}")
            };

            var matches = pattern.Matches(line);
            if (entry.MatchIndex >= matches.Count)
            {
                throw new InvalidOperationException($"Не найдено значение в {entry.FilePath}:{entry.LineNumber}");
            }

            string rawValue = matches[entry.MatchIndex].Value;
            ApplyExtractedValue(profile, entry.Group, entry.Key, rawValue);
        }

        var result = new BotSettings
        {
            DefaultGuildTemplate = profile
        };

        if (profile.Ids.DeveloperUser != 0)
        {
            result.GlobalDevelopers.Add(profile.Ids.DeveloperUser);
        }

        return result;
    }

    private static void ApplyExtractedValue(GuildProfileConfig profile, string group, string key, string rawValue)
    {
        if (group == "Ids")
        {
            ulong parsed = ulong.Parse(rawValue);
            typeof(IdsConfig).GetProperty(key)?.SetValue(profile.Ids, parsed);
        }
        else if (group == "Links")
        {
            typeof(LinksConfig).GetProperty(key)?.SetValue(profile.Links, rawValue.TrimEnd('.'));
        }
        else if (group == "Emoji")
        {
            typeof(EmojiConfig).GetProperty(key)?.SetValue(profile.Emoji, rawValue.TrimEnd('.'));
        }
    }
}
