using NUnit.Framework;
using Umbral.Application.Progression;
using Umbral.Application.Save;
using Umbral.Domain.Progression;

namespace Umbral.Tests.EditMode
{
    public sealed class TavernRulesTests
    {
        [Test]
        public void CharacterCost_StartsAtTen_AndRisesByHalf()
        {
            Assert.AreEqual(10, TavernRules.CharacterCost(0));
            Assert.AreEqual(15, TavernRules.CharacterCost(1));
            Assert.AreEqual(23, TavernRules.CharacterCost(2));
            Assert.AreEqual(34, TavernRules.CharacterCost(3));
            Assert.AreEqual(51, TavernRules.CharacterCost(4));
        }

        [Test]
        public void SameSeed_RollsTheSameHero_AndAnotherSeedCanDiffer()
        {
            uint first = 11;
            uint again = 11;
            HeroRoll a = TavernRules.RollForRace(ref first, "elf");
            HeroRoll b = TavernRules.RollForRace(ref again, "elf");
            Assert.AreEqual(a.PhysicalBase, b.PhysicalBase);
            Assert.AreEqual(a.MagicBase, b.MagicBase);
            Assert.AreEqual(a.PhysicalGrowth, b.PhysicalGrowth);
            Assert.AreEqual(a.MagicGrowth, b.MagicGrowth);

            uint other = 29;
            HeroRoll c = TavernRules.RollForRace(ref other, "elf");
            bool different = c.PhysicalBase != a.PhysicalBase
                || c.MagicBase != a.MagicBase
                || c.PhysicalGrowth != a.PhysicalGrowth
                || c.MagicGrowth != a.MagicGrowth;
            Assert.IsTrue(different);
            Assert.GreaterOrEqual(a.PhysicalBase, 5);
            Assert.LessOrEqual(a.PhysicalBase, 10);
            Assert.GreaterOrEqual(a.MagicBase, 6);
            Assert.LessOrEqual(a.MagicBase, 12);
        }

        [Test]
        public void Power_GrowsWithLevel_AndClassOpensAt36()
        {
            Assert.AreEqual(10, TavernRules.Power(10, 1, 1));
            Assert.AreEqual(45, TavernRules.Power(10, 1, 36));
            Assert.IsFalse(TavernRules.CanChooseClass(35, string.Empty));
            Assert.IsTrue(TavernRules.CanChooseClass(36, string.Empty));
            Assert.IsFalse(TavernRules.CanChooseClass(40, "mage"));
            Assert.IsTrue(TavernRules.IsClass("necromancer"));
            Assert.IsFalse(TavernRules.IsClass("bard"));
        }

        [Test]
        public void Recruit_SpendsRisingGold_AndEquipsOneItem()
        {
            var profile = new ProfileState { ProfileId = "tavern-test", Purse = 50, TavernSeed = 3, TavernReady = true };
            Assert.IsTrue(TavernBook.TryRecruitHero(profile));
            Assert.AreEqual(40, profile.Purse);
            Assert.AreEqual(1, profile.Heroes.Count);
            RecruitedHero hero = profile.Heroes[0];
            int physical = TavernBook.PhysicalOf(profile, hero);
            int magic = TavernBook.MagicOf(profile, hero);
            Assert.IsTrue(TavernBook.TryRecruitItem(profile, "blade"));
            Assert.AreEqual(32, profile.Purse);
            Assert.IsTrue(TavernBook.TryEquip(profile, hero.Id, profile.Items[0].Id));
            Assert.AreEqual(physical + 4, TavernBook.PhysicalOf(profile, hero));
            Assert.AreEqual(magic, TavernBook.MagicOf(profile, hero));
            Assert.IsFalse(TavernBook.TryChooseClass(profile, hero.Id, "mage"));
            hero.Level = 36;
            Assert.IsTrue(TavernBook.TryChooseClass(profile, hero.Id, "mage"));
            Assert.AreEqual("mage", hero.ClassId);
            Assert.IsFalse(TavernBook.TryChooseClass(profile, hero.Id, "knight"));

            string json = ProfileCodec.Write(profile);
            Assert.IsTrue(ProfileCodec.TryRead(json, out ProfileState loaded, out ProfileReadKind kind, out string error), error);
            Assert.AreEqual(ProfileReadKind.Ok, kind);
            Assert.AreEqual(profile.Purse, loaded.Purse);
            Assert.AreEqual(1, loaded.Heroes.Count);
            Assert.AreEqual(hero.RaceId, loaded.Heroes[0].RaceId);
            Assert.AreEqual("mage", loaded.Heroes[0].ClassId);
            Assert.AreEqual(profile.Items[0].Id, loaded.Heroes[0].ItemId);
        }

        [Test]
        public void DifferentProfiles_DoNotShareTheRecruitOrder()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 12; i++)
            {
                var profile = new ProfileState
                {
                    ProfileId = "account-" + i.ToString(),
                    Purse = 10,
                    TavernSeed = 1,
                    TavernReady = true
                };
                Assert.IsTrue(TavernBook.TryRecruitHero(profile));
                seen.Add(profile.Heroes[0].RaceId + ":" + profile.Heroes[0].PhysicalBase + ":" + profile.Heroes[0].MagicBase);
            }

            Assert.Greater(seen.Count, 1);
            var again = new ProfileState { ProfileId = "account-0", Purse = 10, TavernSeed = 1, TavernReady = true };
            Assert.IsTrue(TavernBook.TryRecruitHero(again));
            var first = new ProfileState { ProfileId = "account-0", Purse = 10, TavernSeed = 1, TavernReady = true };
            Assert.IsTrue(TavernBook.TryRecruitHero(first));
            Assert.AreEqual(first.Heroes[0].RaceId, again.Heroes[0].RaceId);
            Assert.AreEqual(first.Heroes[0].PhysicalBase, again.Heroes[0].PhysicalBase);
            Assert.AreEqual(first.Heroes[0].MagicBase, again.Heroes[0].MagicBase);
        }

        [Test]
        public void ClericCompany_NeedsAnAttacker_AndReceivesTheRecruitCost()
        {
            var profile = new ProfileState { Purse = 2, PurchaseCount = 1, TavernReady = true };
            profile.Heroes.Add(new RecruitedHero { Id = "h0", RaceId = "elf", ClassId = "cleric", Level = 36 });
            profile.Heroes.Add(new RecruitedHero { Id = "h1", RaceId = "human", SpecializationId = "cleric_light", Level = 67 });
            Assert.IsFalse(TavernBook.HasAttacker(profile));
            profile.Heroes.Add(new RecruitedHero { Id = "h2", RaceId = "gnoll", Level = 1 });
            Assert.IsTrue(TavernBook.HasAttacker(profile));
            profile.Heroes.RemoveAt(2);
            TavernBook.GrantRecruitGold(profile);
            Assert.AreEqual(TavernRules.CharacterCost(1), profile.Purse);
            profile.Purse = 40;
            TavernBook.GrantRecruitGold(profile);
            Assert.AreEqual(40, profile.Purse);
        }

        [Test]
        public void GoblinGift_ArrivesOnce_AtLevelTen()
        {
            var profile = new ProfileState { ProfileId = "goblin-gift", Purse = 4, PurchaseCount = 2, TavernSeed = 9, TavernReady = true };
            Assert.IsTrue(TavernBook.TryGiftGoblin(profile));
            Assert.AreEqual("goblin", profile.Heroes[0].RaceId);
            Assert.AreEqual(10, profile.Heroes[0].Level);
            Assert.AreEqual(4, profile.Purse);
            Assert.AreEqual(2, profile.PurchaseCount);
            Assert.AreEqual(9, profile.TavernSeed);
            Assert.IsTrue(TavernBook.CanAttack(profile, profile.Heroes[0]));
            Assert.IsFalse(TavernBook.TryGiftGoblin(profile));
            Assert.AreEqual(1, profile.Heroes.Count);
            string json = ProfileCodec.Write(profile);
            Assert.IsTrue(ProfileCodec.TryRead(json, out ProfileState loaded, out ProfileReadKind kind, out string error), error);
            Assert.AreEqual(ProfileReadKind.Ok, kind);
            Assert.IsTrue(loaded.GoblinGift);
            Assert.AreEqual(10, loaded.Heroes[0].Level);
            Assert.IsFalse(TavernBook.TryGiftGoblin(loaded));
        }

        [Test]
        public void SecondRecruit_CostsFifteen_AndCannotOverdraw()
        {
            var profile = new ProfileState { Purse = 10, TavernSeed = 1, TavernReady = true };
            Assert.IsTrue(TavernBook.TryRecruitHero(profile));
            Assert.AreEqual(0, profile.Purse);
            Assert.IsFalse(TavernBook.TryRecruitHero(profile));
            Assert.AreEqual(1, profile.Heroes.Count);
            profile.Purse = 15;
            Assert.IsTrue(TavernBook.TryRecruitHero(profile));
            Assert.AreEqual(0, profile.Purse);
            Assert.AreEqual(2, profile.Heroes.Count);
        }
    }
}
