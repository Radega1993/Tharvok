using NUnit.Framework;
using Umbral.Domain.Content;

namespace Umbral.Tests.EditMode
{
    public sealed class AttackStyleTests
    {
        [Test]
        public void Weapon_BeatsClass_AndUnarmedUsesRace()
        {
            Assert.AreEqual(AttackStyle.Slash, AttackStyle.Resolve("gnoll", string.Empty, string.Empty));
            Assert.AreEqual(AttackStyle.Projectile, AttackStyle.Resolve("elf", string.Empty, string.Empty));
            Assert.AreEqual(AttackStyle.Burn, AttackStyle.Resolve("goblin", string.Empty, string.Empty));
            Assert.AreEqual(AttackStyle.Burn, AttackStyle.Resolve("draxxis", string.Empty, string.Empty));
            Assert.AreEqual(AttackStyle.Slash, AttackStyle.Resolve("dwarf", string.Empty, string.Empty));
            Assert.AreEqual(AttackStyle.Slash, AttackStyle.Resolve("orc", string.Empty, string.Empty));
            Assert.AreEqual(AttackStyle.Slash, AttackStyle.Resolve("groshak", string.Empty, string.Empty));
            Assert.AreEqual(AttackStyle.Slash, AttackStyle.Resolve("human", string.Empty, string.Empty));
            Assert.AreEqual(AttackStyle.Projectile, AttackStyle.Resolve("korax", string.Empty, string.Empty));
            Assert.AreEqual(AttackStyle.Projectile, AttackStyle.Resolve("lincer", string.Empty, string.Empty));

            Assert.AreEqual(AttackStyle.Slash, AttackStyle.Resolve("elf", "mage", "sword"));
            Assert.AreEqual(AttackStyle.Projectile, AttackStyle.Resolve("gnoll", "berserker", "bow"));
            Assert.AreEqual(AttackStyle.Projectile, AttackStyle.Resolve("orc", "knight", "crossbow"));
            Assert.AreEqual(AttackStyle.Burn, AttackStyle.Resolve("gnoll", "knight", "staff"));
            Assert.AreEqual(AttackStyle.Shadow, AttackStyle.Resolve("human", "warlock", "orb"));
            Assert.AreEqual(AttackStyle.Poison, AttackStyle.Resolve("elf", "druid_thorns", "grimoire"));

            Assert.AreEqual(AttackStyle.Slash, AttackStyle.Resolve("goblin", "assassin", string.Empty));
            Assert.AreEqual(AttackStyle.Projectile, AttackStyle.Resolve("dwarf", "sentinel_marksman", string.Empty));
            Assert.AreEqual(AttackStyle.Shadow, AttackStyle.Resolve("orc", "necromancer_blight", string.Empty));
            Assert.AreEqual(AttackStyle.Burn, AttackStyle.Resolve("gnoll", "shaman_storm", string.Empty));
            Assert.AreEqual(AttackStyle.Projectile, AttackStyle.Resolve("human", "mage_frost", string.Empty));
            Assert.AreEqual(AttackStyle.Aura, AttackStyle.Resolve("elf", "cleric", "sword"));
            Assert.AreEqual(AttackStyle.Aura, AttackStyle.Resolve("dwarf", "cleric_luminary", string.Empty));
        }
    }
}
