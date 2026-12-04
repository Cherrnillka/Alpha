using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed partial class PlayerHubModule
{
    [ModalInteraction("modal_hub:slots")]
    public async Task OnSlotsModalAsync(SlotGameModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        string coin = cfg.Emoji.Coin;

        int game = modal.Mode.Trim() == "5" ? 5 : 3;
        if (!double.TryParse(modal.Bet.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double amount) || amount < 25 || amount > 10000)
        {
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: $"❌ Ставка должна быть числом от 25 до 10 000 {coin}.");
            return;
        }

        var myAcc = await nrpRepo.GetAccountAsync(guildId, Context.User.Id);
        if (myAcc.Money < amount)
        {
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: $"❌ У вас недостаточно {coin} для ставки {amount}!");
            return;
        }

        await DeferMenuUpdateAsync();

        string[] elements = ["🔴", "🟠", "🟡", "🟢", "🔵", "🖤", "🤍"];
        int[] weights = [450, 250, 500, 300, 350, 2, 1];
        int totalWeight = weights.Sum();

        string PickWeighted()
        {
            int roll = Rng.Next(0, totalWeight);
            int cumulative = 0;
            for (int idx = 0; idx < elements.Length; idx++)
            {
                cumulative += weights[idx];
                if (roll < cumulative) return elements[idx];
            }
            return elements[0];
        }

        int totalCells = game * game;
        var seq = Enumerable.Range(0, totalCells).Select(_ => PickWeighted()).ToList();

        double seriesReward = game == 3 ? 4.0 : 1.5;
        int lox = 0;
        string lastElement = string.Empty;
        var series = new List<double> { 0.0 };

        string gridDisplay = $"🎰 **Слоты {game}x{game} (Ставка: {amount} {coin})**\n";
        for (int i = 1; i <= seq.Count; i++)
        {
            string element = seq[i - 1];
            if (lastElement == element)
                series.Add((series[^1] + seriesReward) * 2.0);
            else if (element == "🖤") { series.Add(-100.0); lox -= 1; }
            else if (element == "🤍") { series.Add(50.0); lox += 1; }
            else series.Add(0.0);

            gridDisplay += element;
            lastElement = element;

            if (i % game == 0)
            {
                gridDisplay += "\n";
                lastElement = string.Empty;
                if (i < seq.Count)
                {
                    await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: gridDisplay.TrimEnd());
                    await Task.Delay(450);
                }
            }
        }

        double mix = amount switch
        {
            > 5000 => 2.0,
            5000 => 1.5,
            > 1000 => 1.2,
            >= 500 => 1.0,
            _ => 3.0
        };

        for (int idx = 0; idx < series.Count; idx++)
        {
            double ser = series[idx];
            if (ser > 9)
                series[idx] = ser / 2.0 * Math.Sqrt(amount) * mix - (ser * game * Math.Sqrt(amount)) * (mix / 100.0);
            else if (Math.Abs(ser - 9) < 0.001)
                series[idx] = ser * Math.Sqrt(amount) * mix - (ser * game * Math.Sqrt(amount)) * (mix / 500.0);
            else if (Math.Abs(ser - 8) < 0.001)
                series[idx] = ser / (game * 2.0) * Math.Sqrt(amount) * mix - (ser * game * Math.Sqrt(amount)) * (mix / 300.0);
            else if (Math.Abs(ser - 3) < 0.001)
                series[idx] = ser * Math.Sqrt(amount) * mix - (ser * game * Math.Sqrt(amount)) * (mix / 1000.0);
            else if (ser > 0)
                series[idx] = ser * Math.Sqrt(amount) * mix - (ser * game * Math.Sqrt(amount)) * (mix / 100.0);
            else
                series[idx] = ser * Math.Sqrt(amount) * (mix / 4.0) - (Math.Abs(ser - 3.0) * game * Math.Sqrt(amount)) * (mix / 20.0);
        }

        double gain = series.Sum();
        gain += game == 3 ? Math.Abs(gain) / 10.0 : Math.Abs(gain) / 5.0;
        gain = Math.Round(gain, 2);

        if (gain < amount && lox == 0) gain = -amount;
        else if (gain > amount && lox == 0) gain -= amount;

        var refreshedUserAcc = await nrpRepo.GetAccountAsync(guildId, Context.User.Id);
        double newUserBalance = refreshedUserAcc.Money + gain;
        await nrpRepo.SetBalanceAsync(guildId, Context.User.Id, newUserBalance);

        var botAcc = await nrpRepo.GetAccountAsync(guildId, Context.Client.CurrentUser.Id);
        double newBotBalance = botAcc.Money - gain;
        await nrpRepo.SetBalanceAsync(guildId, Context.Client.CurrentUser.Id, newBotBalance);

        string outcomeText = gain > 0
            ? $"🎉 **Выигрыш:** `+{Math.Round(gain)}` {coin}"
            : gain < 0
                ? $"💸 **Проигрыш:** `-{Math.Round(Math.Abs(gain))}` {coin}"
                : $"⚖️ **Вы вышли в 0!** (`{amount}` {coin})";

        string finalNotice = $"{gridDisplay}{outcomeText} | Баланс Бота: `{Math.Round(newBotBalance, 2)}` {coin}";
        await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: finalNotice);
    }
}
