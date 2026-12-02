using MrX.Armory;
using MrX.Rewards;
using MrX.Save;

namespace MrX.Development
{
    // Uses the existing reward delivery path for currency, equipment, hero cards and runes.
    public sealed class DeveloperGrantService
    {
        private readonly DeveloperToolsSettings settings;
        private readonly ILuckyRewardDelivery delivery;
        private readonly ISaveManager saves;
        private readonly bool editor, developmentBuild;
        private bool busy;
        public DeveloperGrantService(DeveloperToolsSettings settings, ILuckyRewardDelivery delivery,
            ISaveManager saves, bool editor, bool developmentBuild)
        { this.settings = settings; this.delivery = delivery; this.saves = saves; this.editor = editor; this.developmentBuild = developmentBuild; }
        public bool GrantCurrency(string id, int amount, out string message)
        {
            if (id != "gold" && id != "gem" && id != EquipmentRuneSockets.HammerCurrencyId)
            { message = "Unsupported currency."; return false; }
            return Grant(new LuckyPrize { kind = LuckyRewardKind.Currency, currencyId = id }, amount, out message);
        }

        public bool GrantRune(RuneData rune, int amount, out string message)
        {
            if (!rune || RuneInventory.Find(rune.Id) != rune)
            { message = "Select registered rune."; return false; }
            return Grant(new LuckyPrize { kind = LuckyRewardKind.Rune, rune = rune }, amount, out message);
        }

        public bool GrantHeroCards(HeroShardDefinition shard, int amount, out string message)
        {
            var hero = shard ? shard.Hero : null;
            if (!settings || !settings.armory || !hero || hero.Shard != shard ||
                string.IsNullOrEmpty(hero.Id) || settings.armory.GetHero(hero.Id) != hero)
            { message = "Cannot grant Hero Cards."; return false; }
            return Grant(new LuckyPrize { kind = LuckyRewardKind.HeroShard, heroShard = shard }, amount, out message);
        }

        public bool GrantItem(ItemData item, out string message)
        {
            if (!settings || !settings.armory || !item || settings.armory.GetItem(item.Id) != item)
            { message = "Select registered equipment."; return false; }
            return Grant(new LuckyPrize { kind = LuckyRewardKind.Equipment, item = item }, 1, out message);
        }
        private bool Grant(LuckyPrize prize, int amount, out string message)
        {
            message = "Developer tools disabled.";
            if (!settings || !settings.Allows(editor, developmentBuild) || busy) return false;
            if (amount <= 0 || saves == null || delivery == null ||
                !delivery.Resolve(prize, amount, 0, out var grant))
            { message = "Cannot grant: invalid amount, full balance or unavailable reward."; return false; }
            busy = true;
            try
            {
                try { delivery.Grant(grant); }
                finally { saves.Save(); }
                message = "+" + grant.amount.ToString("N0") + " " + grant.title +
                    (grant.queuedEquipment ? " (queued: bag full)" : " (saved)");
                return true;
            }
            finally { busy = false; }
        }
    }
}
