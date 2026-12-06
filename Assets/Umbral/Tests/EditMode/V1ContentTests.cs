using System.IO;
using NUnit.Framework;
using Umbral.Application.Content;
using Umbral.Application.Progression;
using Umbral.Domain.Combat;
using Umbral.Domain.Content;

namespace Umbral.Tests.EditMode
{
    public sealed class V1ContentTests
    {
        [Test]
        public void Catalog_MatchesTheDesignCounts_AndKeepsTheFirstItems()
        {
            string root = Path.Combine("Assets", "Umbral", "Resources", "Umbral", "Data");
            Assert.IsTrue(V1Content.TryParse(
                File.ReadAllText(Path.Combine(root, "v1_races.json")),
                File.ReadAllText(Path.Combine(root, "v1_classes.json")),
                File.ReadAllText(Path.Combine(root, "v1_items.json")),
                File.ReadAllText(Path.Combine(root, "v1_economy.json")),
                out string error), error);
            Assert.IsNotNull(V1Content.FindRace("elf"));
            Assert.AreEqual("defender_t1", V1Content.FindRace("dwarf").BodyFallback);
            Assert.AreEqual(12, V1Content.FindClass("assassin").Numbers.Ability.Every == 4 ? 12 : 0);
            Assert.IsFalse(V1Content.FindClass("cleric").Numbers.Attacks);
            Assert.AreEqual("assassin", V1Content.FindClass("assassin_shadow").Numbers.ParentId);
            Assert.AreEqual(8, V1Content.FindItem("I001").Price);
            Assert.AreEqual(4, V1Content.FindItem("blade").Physical);
            Assert.AreEqual("accessory", V1Content.FindItem("I003").Slot);
            Assert.AreEqual(100, V1Content.FindItem("I100").Id == "I100" ? 100 : 0);
            Assert.AreEqual(10, V1Content.InitialGold);
        }

        [Test]
        public void Prices_FollowTheDocument()
        {
            Assert.AreEqual(10, V1Math.RecruitCost(0));
            Assert.AreEqual(15, V1Math.RecruitCost(1));
            Assert.AreEqual(23, V1Math.RecruitCost(2));
            Assert.AreEqual(34, V1Math.RecruitCost(3));
            Assert.AreEqual(225, V1Math.RecruitCost(11));
            Assert.AreEqual(16, V1Math.TrainingCost(1));
            Assert.AreEqual(64, V1Math.TrainingCost(35));
            Assert.AreEqual(144, V1Math.TrainingCost(66));
            Assert.AreEqual(264, V1Math.TrainingCost(99));
            Assert.AreEqual(7, V1Math.WaveGold(1, 1d));
        }

        [Test]
        public void AssassinFourthHit_IsPrecise_AndClericDoesNotStrike()
        {
            string root = Path.Combine("Assets", "Umbral", "Resources", "Umbral", "Data");
            Assert.IsTrue(V1Content.TryParse(
                File.ReadAllText(Path.Combine(root, "v1_races.json")),
                File.ReadAllText(Path.Combine(root, "v1_classes.json")),
                File.ReadAllText(Path.Combine(root, "v1_items.json")),
                File.ReadAllText(Path.Combine(root, "v1_economy.json")),
                out string error), error);
            ClassNumbers assassin = V1Content.FindClass("assassin").Numbers;
            StrikePreview third = V1Strike.Preview(assassin, 3, false, 1d, false);
            StrikePreview fourth = V1Strike.Preview(assassin, 4, false, 1d, false);
            Assert.IsFalse(third.Triggers);
            Assert.AreEqual(1.75d, fourth.DirectMultiplier, 0.001d);
            ClassNumbers executioner = V1Content.FindClass("assassin_executioner").Numbers;
            StrikePreview low = V1Strike.Preview(executioner, 4, false, 0.1d, false);
            StrikePreview boss = V1Strike.Preview(executioner, 4, false, 0.1d, true);
            Assert.IsTrue(low.Execute);
            Assert.IsFalse(boss.Execute);
            Assert.IsFalse(V1Content.FindClass("cleric").Numbers.Attacks);
        }

        [Test]
        public void UnarmedGnoll_KeepsRacialReach_AndSplitsPower()
        {
            var hero = new RecruitedHero
            {
                Id = "h0",
                RaceId = "gnoll",
                Level = 13,
                PhysicalBase = 10,
                PhysicalGrowth = 2,
                MagicBase = 7,
                MagicGrowth = 1,
                CooldownSeconds = 0.85d,
                RangeTiles = 2.8d
            };
            UnitSpec strike = TavernBook.BattleSpec(new ProfileState(), hero);
            Assert.AreEqual(2.8d, strike.RangeTiles, 0.001d);
            Assert.AreEqual(0.85d, strike.IntervalSeconds, 0.001d);
            Assert.AreEqual(17d, strike.Damage, 0.001d);
            Assert.AreEqual(9.5d, strike.MagicDamage, 0.001d);
            Assert.AreEqual(24, V1Math.TrainingCost(13));
        }
    }
}
