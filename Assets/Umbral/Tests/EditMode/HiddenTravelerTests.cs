using NUnit.Framework;
using Umbral.Application.Progression;
using Umbral.Application.Save;
using Umbral.Domain.Progression;

namespace Umbral.Tests.EditMode
{
    public sealed class HiddenTravelerTests
    {
        [Test]
        public void ForgeRhythm_AcceptsThreeHits_APause_AndTwoHits()
        {
            Assert.IsTrue(HiddenTravelers.ForgeMatches(new[] { 0.2d, 0.25d, 1.4d, 0.2d }));
            Assert.IsTrue(HiddenTravelers.ForgeMatches(new[] { 0.05d, 0.9d, 1d, 0.99d }));
            Assert.IsTrue(HiddenTravelers.ForgeMatches(new[] { 0.2d, 0.2d, 3d, 0.2d }));
            Assert.IsFalse(HiddenTravelers.ForgeMatches(new[] { 0.2d, 0.2d, 0.8d, 0.2d }));
            Assert.IsFalse(HiddenTravelers.ForgeMatches(new[] { 0.2d, 0.2d, 3.1d, 0.2d }));
            Assert.IsFalse(HiddenTravelers.ForgeMatches(new[] { 0.2d, 1.2d, 1.4d, 0.2d }));
            Assert.IsFalse(HiddenTravelers.ForgeMatches(new[] { 0.2d, 0.2d, 1.4d }));
        }

        [Test]
        public void Grant_ArrivesOnce_WithoutTouchingTheTavern()
        {
            var profile = new ProfileState { Purse = 40, PurchaseCount = 3, TavernSeed = 19, Stars = 4, TavernReady = true };
            Assert.IsTrue(HiddenTravelers.TryGrant(profile, HiddenTravelers.Forge));
            RecruitedHero hero = profile.Heroes[0];
            Assert.AreEqual("Borgrin", hero.Name);
            Assert.AreEqual("dwarf", hero.RaceId);
            Assert.AreEqual(5, hero.Level);
            Assert.AreEqual(string.Empty, hero.ClassId);
            Assert.AreEqual(string.Empty, hero.WeaponId);
            Assert.AreEqual("B", TavernRules.Quality(hero.RaceId, hero.PhysicalBase, hero.PhysicalGrowth, hero.MagicBase, hero.MagicGrowth));
            Assert.AreEqual(40, profile.Purse);
            Assert.AreEqual(3, profile.PurchaseCount);
            Assert.AreEqual(19, profile.TavernSeed);
            Assert.AreEqual(4, profile.Stars);
            Assert.IsFalse(HiddenTravelers.TryGrant(profile, HiddenTravelers.Forge));
            Assert.AreEqual(1, profile.Heroes.Count);
            Assert.IsFalse(HiddenTravelers.TryGrant(profile, HiddenTravelers.Goblin));
        }

        [Test]
        public void NineTravelers_PlusTheGoblin_UnlockTheTitle_AndRoundTrip()
        {
            var profile = new ProfileState { ProfileId = "travelers", Purse = 7, PurchaseCount = 1, TavernSeed = 3, TavernReady = true };
            Assert.IsTrue(TavernBook.TryGiftGoblin(profile));
            Assert.AreEqual(10, profile.Heroes[0].Level);
            Assert.AreEqual(8, profile.Heroes[0].PhysicalBase);
            Assert.AreEqual(13, profile.Heroes[0].MagicBase);
            string[] ids =
            {
                HiddenTravelers.Forge, HiddenTravelers.Leaves, HiddenTravelers.Peak, HiddenTravelers.Horizon,
                HiddenTravelers.Shadow, HiddenTravelers.Ember, HiddenTravelers.Oath, HiddenTravelers.Warrior, HiddenTravelers.Pack
            };
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.IsTrue(HiddenTravelers.TryGrant(profile, ids[i]));
                string grade = TavernRules.Quality(profile.Heroes[profile.Heroes.Count - 1].RaceId, profile.Heroes[profile.Heroes.Count - 1].PhysicalBase, profile.Heroes[profile.Heroes.Count - 1].PhysicalGrowth, profile.Heroes[profile.Heroes.Count - 1].MagicBase, profile.Heroes[profile.Heroes.Count - 1].MagicGrowth);
                Assert.AreNotEqual("S+", grade, ids[i]);
            }

            Assert.AreEqual(10, HiddenTravelers.Found(profile));
            Assert.IsTrue(profile.TravelerTitle);
            Assert.AreEqual(7, profile.Purse);
            Assert.AreEqual(1, profile.PurchaseCount);
            Assert.AreEqual(3, profile.TavernSeed);
            Assert.AreEqual(0, profile.Stars);
            string json = ProfileCodec.Write(profile);
            Assert.IsTrue(ProfileCodec.TryRead(json, out ProfileState loaded, out _, out string error), error);
            Assert.IsTrue(loaded.GoblinGift);
            Assert.IsTrue(loaded.TravelerTitle);
            Assert.AreEqual(10, HiddenTravelers.Found(loaded));
            Assert.AreEqual("Thorgak", loaded.Heroes[3].Name);
            Assert.AreEqual(8, loaded.Heroes[3].Level);
        }

        [Test]
        public void PawTrail_AdvancesInOrder_AndKeepsProgress()
        {
            var profile = new ProfileState();
            Assert.IsFalse(HiddenTravelers.TapPaw(profile, 1));
            Assert.AreEqual(0, profile.TravelerPaw);
            Assert.IsFalse(HiddenTravelers.TapPaw(profile, 0));
            Assert.AreEqual(1, profile.TravelerPaw);
            Assert.IsFalse(HiddenTravelers.TapPaw(profile, 0));
            Assert.IsFalse(HiddenTravelers.TapPaw(profile, 2));
            Assert.IsFalse(HiddenTravelers.TapPaw(profile, 1));
            Assert.IsFalse(HiddenTravelers.TapPaw(profile, 2));
            Assert.IsTrue(HiddenTravelers.TapPaw(profile, 3));
            Assert.AreEqual(4, profile.TravelerPaw);
        }

        [Test]
        public void BraziersAndRunes_ResetWhenTheOrderBreaks()
        {
            int step = 0;
            step = HiddenTravelers.Advance(step, 0, HiddenTravelers.BrazierOrder);
            step = HiddenTravelers.Advance(step, 1, HiddenTravelers.BrazierOrder);
            step = HiddenTravelers.Advance(step, 2, HiddenTravelers.BrazierOrder);
            Assert.AreEqual(0, HiddenTravelers.Advance(step, 1, HiddenTravelers.BrazierOrder));
            step = 0;
            step = HiddenTravelers.Advance(step, 0, HiddenTravelers.BrazierOrder);
            step = HiddenTravelers.Advance(step, 1, HiddenTravelers.BrazierOrder);
            step = HiddenTravelers.Advance(step, 2, HiddenTravelers.BrazierOrder);
            Assert.AreEqual(4, HiddenTravelers.Advance(step, 0, HiddenTravelers.BrazierOrder));
            Assert.AreEqual(3, HiddenTravelers.Advance(HiddenTravelers.Advance(HiddenTravelers.Advance(0, 0, HiddenTravelers.RuneOrder), 1, HiddenTravelers.RuneOrder), 2, HiddenTravelers.RuneOrder));
        }

        [Test]
        public void Oath_NeedsTheThreeWords_InOrder()
        {
            var profile = new ProfileState();
            HiddenTravelers.NoteWord(profile, "pass");
            HiddenTravelers.NoteWord(profile, "forest");
            Assert.IsFalse(HiddenTravelers.WordsReady(profile));
            HiddenTravelers.NoteWord(profile, "ridge");
            Assert.IsTrue(HiddenTravelers.WordsReady(profile));
            Assert.IsTrue(HiddenTravelers.WordKnown(profile, "pass"));
            int step = HiddenTravelers.Advance(0, 0, HiddenTravelers.OathOrder);
            step = HiddenTravelers.Advance(step, 2, HiddenTravelers.OathOrder);
            Assert.AreEqual(0, step);
            step = HiddenTravelers.Advance(0, 0, HiddenTravelers.OathOrder);
            step = HiddenTravelers.Advance(step, 1, HiddenTravelers.OathOrder);
            Assert.AreEqual(3, HiddenTravelers.Advance(step, 2, HiddenTravelers.OathOrder));
        }

        [Test]
        public void Warrior_CountsManualFalls_AndIgnoresAShortMemory()
        {
            var profile = new ProfileState();
            HiddenTravelers.NoteCheckpoint(profile, "forest", 14);
            Assert.IsFalse(HiddenTravelers.WarriorReady(profile, "forest", 14));
            HiddenTravelers.NoteCheckpoint(profile, "forest", 14);
            Assert.AreEqual(2, HiddenTravelers.Falls(profile, "forest", 14));
            Assert.IsTrue(HiddenTravelers.WarriorReady(profile, "forest", 14));
            Assert.IsFalse(HiddenTravelers.WarriorReady(profile, "forest", 15));
            Assert.IsFalse(HiddenTravelers.WarriorReady(profile, "pass", 14));
        }

        [Test]
        public void Peak_NeedsTenQuietIntactWaves_WithThreeHeroes()
        {
            int streak = 0;
            for (int i = 0; i < 9; i++)
                streak = HiddenTravelers.AdvancePeak(streak, 3, false, true, true);
            Assert.AreEqual(9, streak);
            Assert.AreEqual(0, HiddenTravelers.AdvancePeak(streak, 4, false, true, true));
            Assert.AreEqual(0, HiddenTravelers.AdvancePeak(9, 3, true, true, true));
            Assert.AreEqual(0, HiddenTravelers.AdvancePeak(9, 3, false, false, true));
            Assert.AreEqual(10, HiddenTravelers.AdvancePeak(9, 3, false, true, true));
        }

        [Test]
        public void Pack_RequiresSixDifferentRaces()
        {
            Assert.IsFalse(HiddenTravelers.DistinctCompany(new[] { "dwarf", "elf", "orc", "human", "gnoll" }));
            Assert.IsFalse(HiddenTravelers.DistinctCompany(new[] { "dwarf", "elf", "orc", "human", "gnoll", "dwarf" }));
            Assert.IsTrue(HiddenTravelers.DistinctCompany(new[] { "dwarf", "elf", "groshak", "korax", "lincer", "goblin" }));
        }
    }
}
