using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Farming;

public class FarmModsTests
{
    [Fact]
    public void EveryCorpusWaystoneAndTabletModIsFoundAndRewardsAddUpToProperties()
    {
        foreach (var (name, text) in TestData.Items("poe2"))
        {
            if (CraftItem.Parse(text) is not { } item || FarmVerdict.KindOf(item.ItemClass) is not { } kind)
                continue;
            var pool = TestData.FarmPool(kind);
            var sums = new Dictionary<FarmRewardKind, double>();
            var allRewards = true;
            foreach (var mod in item.Mods)
            {
                var match = pool.Find(mod.Lines, mod.Kind);
                Assert.True(match != null, $"{name}: {string.Join(" / ", mod.Lines)} not found");
                var rewards = match.RewardsFor(mod.Lines);
                allRewards &= rewards != null;
                foreach (var reward in rewards ?? [])
                    sums[reward.Kind] = sums.GetValueOrDefault(reward.Kind) + reward.Value;
            }
            if (kind != FarmItemKind.Waystone || !allRewards || item.Mods.Count == 0)
                continue;
            var properties = FarmMods.Properties(text);
            foreach (var key in properties.Keys.Union(sums.Keys.Where(k => k is not (FarmRewardKind.Other or FarmRewardKind.Effectiveness))))
                Assert.InRange(properties.GetValueOrDefault(key) - sums.GetValueOrDefault(key), -0.5, 0.5);
        }
    }

    [Fact]
    public void TabletTradeQueryIsInstantBuyoutWithTenUsesAndModMinimum()
    {
        var pool = TestData.FarmPool(FarmItemKind.Tablet);
        var surpass = pool.Mods.First(m => m.Key.Contains("Surpassing chance to Duplicate", StringComparison.OrdinalIgnoreCase));
        var part = new FarmPart { Item = FarmItemKind.Tablet, Tablet = surpass.Tablet, Rules = [new FarmRule(surpass.Key, FarmRuleMode.Want, 35)] };

        var query = new FarmTrade(pool, TestData.Poe2TradeStats).Build(part).Query.ToJsonString();

        foreach (var expected in new[] { "\"securable\"", $"\"{FarmTrade.UsesRemainingStat}\"", "\"min\":10", "\"min\":35" })
            Assert.Contains(expected, query);
    }
}
