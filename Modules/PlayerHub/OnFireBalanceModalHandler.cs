using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed partial class PlayerHubModule
{
    [ModalInteraction("modal_hub:fire")]
    public async Task OnFireBalanceModalAsync(FireBalanceModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        string coin = cfg.Emoji.Coin;
        ulong targetId = ParseDiscordId(modal.TargetUser);

        if (targetId == 0)
        {
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: "❌ Укажите корректный ID игрока.");
            return;
        }

        var myAcc = await nrpRepo.GetAccountAsync(guildId, Context.User.Id);
        if (myAcc.Money < 200.0)
        {
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: $"❌ У вас нет 200 {coin} для поджога.");
            return;
        }

        await nrpRepo.SetBalanceAsync(guildId, Context.User.Id, myAcc.Money - 200.0);
        var targetAcc = await nrpRepo.GetAccountAsync(guildId, targetId);

        if (Rng.Next(1, 3) == 1 && !cfg.IsPremium(targetId))
        {
            double newTargetBalance = targetAcc.Money * (Rng.Next(80, 96) / 100.0);
            double burned = Math.Round(targetAcc.Money - newTargetBalance, 2);
            await nrpRepo.SetBalanceAsync(guildId, targetId, newTargetBalance);
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: $"🔥 О ужас! Кошелёк <@{targetId}> охватил огонь! Сгорело **{burned}** {coin}!");
            return;
        }

        if (Rng.Next(1, 3) == 1)
        {
            double newMyBalance = (myAcc.Money - 100.0) * (Rng.Next(80, 96) / 100.0);
            double burnedSelf = Math.Round(myAcc.Money - newMyBalance, 2);
            await nrpRepo.SetBalanceAsync(guildId, Context.User.Id, newMyBalance);
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: $"💥 Огонь перекинулся на вас! В пожаре сгорело **{burnedSelf}** {coin}.");
            return;
        }

        await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: "💨 Огонь не успел разгореться, его быстро потушили.");
    }
}
