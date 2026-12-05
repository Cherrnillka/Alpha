using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;

namespace AlphaBot.Services;

public sealed class NrpEconomyService(
    NrpRepository nrpRepo,
    ClanRepository clanRepo,
    SettingsManager settings)
{
    public async Task ChangeMoneyForMessageAsync(ulong guildId, int messageLen, ulong authorId, int modifier = 1)
    {
        double deltaMoney = (messageLen * 0.0005 + 0.025) * modifier;
        var account = await nrpRepo.GetAccountAsync(guildId, authorId);
        var guildCfg = settings.GetGuildConfig(guildId);

        string todayStr = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");
        string yesterdayStr = DateOnly.FromDateTime(DateTime.Now.AddDays(-1)).ToString("yyyy-MM-dd");

        if (string.IsNullOrEmpty(account.Date) && account.Series == 0)
        {
            await nrpRepo.UpdateMoneyAndStreakAsync(guildId, authorId, account.Money + deltaMoney, 1, todayStr);
            return;
        }

        int series = account.Series;
        if (account.Date == yesterdayStr)
        {
            series += 1;
        }
        else if (account.Date != todayStr)
        {
            series = 1;
        }

        deltaMoney *= Math.Sqrt(series / 2.0);

        if (guildCfg.IsPremium(authorId))
        {
            deltaMoney *= 4.0;
        }

        if (account.ClanRole.HasValue)
        {
            var clan = await clanRepo.GetByRoleAsync(guildId, account.ClanRole.Value);
            if (clan is not null)
            {
                double clanMultiplier = clan.Level switch
                {
                    0 => 1.25,
                    1 => 1.50,
                    2 => 2.00,
                    3 => 2.50,
                    4 => 3.50,
                    _ => 1.00
                };
                deltaMoney *= clanMultiplier;
            }
        }

        await nrpRepo.UpdateMoneyAndStreakAsync(guildId, authorId, account.Money + deltaMoney, series, todayStr);
    }
}
