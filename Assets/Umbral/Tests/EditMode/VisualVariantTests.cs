using System.IO;
using NUnit.Framework;
using Umbral.Application.Content;
using Umbral.Application.Progression;
using Umbral.Domain.Content;

namespace Umbral.Tests.EditMode
{
    public sealed class VisualVariantTests
    {
        [Test]
        public void Picture_FollowsTheSavedChoice_AndCancelKeepsThePreviousOne()
        {
            Assert.AreEqual("base", VisualVariant.Id(1, string.Empty, string.Empty));
            Assert.AreEqual("base", VisualVariant.Id(35, string.Empty, string.Empty));
            Assert.AreEqual("base", VisualVariant.Id(35, "mage", string.Empty));
            Assert.AreEqual("mage", VisualVariant.Id(36, "mage", string.Empty));
            Assert.AreEqual("mage", VisualVariant.Id(66, "mage", string.Empty));
            Assert.AreEqual("mage", VisualVariant.Id(67, "mage", string.Empty));
            Assert.AreEqual("mage_frost", VisualVariant.Id(67, "mage", "mage_frost"));
            Assert.AreEqual("mage_frost", VisualVariant.Id(100, "mage", "mage_frost"));

            var profile = new ProfileState { ProfileId = "visual", Purse = 8, TavernSeed = 1, TavernReady = true };
            profile.Heroes.Add(new RecruitedHero { Id = "h0", RaceId = "elf", Level = 35 });
            Assert.IsFalse(TavernBook.TryTrain(profile, "h0", string.Empty));
            Assert.AreEqual(35, profile.Heroes[0].Level);
            Assert.AreEqual("base", VisualVariant.Id(profile.Heroes[0].Level, profile.Heroes[0].ClassId, profile.Heroes[0].SpecializationId));
            Assert.AreEqual(8, profile.Purse);

            Assert.IsTrue(TavernBook.TryTrain(profile, "h0", "mage"));
            Assert.AreEqual(36, profile.Heroes[0].Level);
            Assert.AreEqual("mage", profile.Heroes[0].ClassId);
            Assert.AreEqual("mage", VisualVariant.Id(profile.Heroes[0].Level, profile.Heroes[0].ClassId, profile.Heroes[0].SpecializationId));
            profile.Heroes[0].Level = 66;
            profile.Purse = 18;
            string root = Path.Combine("Assets", "Umbral", "Resources", "Umbral", "Data");
            Assert.IsTrue(V1Content.TryParse(
                File.ReadAllText(Path.Combine(root, "v1_races.json")),
                File.ReadAllText(Path.Combine(root, "v1_classes.json")),
                File.ReadAllText(Path.Combine(root, "v1_items.json")),
                File.ReadAllText(Path.Combine(root, "v1_economy.json")),
                out string error), error);
            Assert.IsFalse(TavernBook.TryTrain(profile, "h0", "knight_vanguard"));
            Assert.AreEqual(66, profile.Heroes[0].Level);
            Assert.AreEqual(string.Empty, profile.Heroes[0].SpecializationId);
            Assert.AreEqual("mage", VisualVariant.Id(66, "mage", string.Empty));
            Assert.IsTrue(TavernBook.TryTrain(profile, "h0", "mage_frost"));
            Assert.AreEqual(67, profile.Heroes[0].Level);
            Assert.AreEqual("mage_frost", profile.Heroes[0].SpecializationId);
            Assert.AreEqual("mage_frost", VisualVariant.Id(profile.Heroes[0].Level, profile.Heroes[0].ClassId, profile.Heroes[0].SpecializationId));
        }
    }
}
