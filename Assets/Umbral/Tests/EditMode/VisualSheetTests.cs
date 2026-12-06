using System.IO;
using NUnit.Framework;
using Umbral.Application.Content;
using Umbral.Infrastructure.UnityAdapters;
using UnityEngine;

namespace Umbral.Tests.EditMode
{
    public sealed class VisualSheetTests
    {
        static readonly string[] Races =
        {
            "dwarf", "elf", "groshak", "korax", "lincer", "goblin", "draxxis", "human", "orc", "gnoll"
        };

        [Test]
        public void EveryCombination_ResolvesItsOwnSprite()
        {
            string root = Path.Combine("Assets", "Umbral", "Resources", "Umbral", "Data");
            Assert.IsTrue(V1Content.TryParse(
                File.ReadAllText(Path.Combine(root, "v1_races.json")),
                File.ReadAllText(Path.Combine(root, "v1_classes.json")),
                File.ReadAllText(Path.Combine(root, "v1_items.json")),
                File.ReadAllText(Path.Combine(root, "v1_economy.json")),
                out string error), error);

            var rank1 = new System.Collections.Generic.List<ClassCard>();
            var rank2 = new System.Collections.Generic.List<ClassCard>();
            V1Content.CopyRank(1, rank1);
            V1Content.CopyRank(2, rank2);
            Assert.AreEqual(12, rank1.Count);
            Assert.AreEqual(24, rank2.Count);
            int pictures = 0;
            for (int r = 0; r < Races.Length; r++)
            {
                TharvokVisualSheet basis = Load(Races[r] + "_base");
                Assert.IsNotNull(basis.Find("base"), Races[r] + " base");
                pictures++;
                TharvokVisualSheet first = Load(Races[r] + "_rank1");
                TharvokVisualSheet second = Load(Races[r] + "_rank2");
                for (int i = 0; i < rank1.Count; i++)
                {
                    Assert.IsNotNull(first.Find(rank1[i].Id), Races[r] + " " + rank1[i].Id);
                    Assert.IsNull(second.Find(rank1[i].Id), Races[r] + " rank2 must not stand in for " + rank1[i].Id);
                    pictures++;
                }

                for (int i = 0; i < rank2.Count; i++)
                {
                    Assert.AreEqual(2, rank2[i].Numbers.Rank);
                    Assert.IsNotNull(V1Content.FindClass(rank2[i].Numbers.ParentId));
                    Assert.IsNotNull(second.Find(rank2[i].Id), Races[r] + " " + rank2[i].Id);
                    Assert.IsNull(first.Find(rank2[i].Id));
                    pictures++;
                }
            }

            int items = 0;
            for (int n = 1; n <= 100; n++)
            {
                string id = "I" + n.ToString("000");
                ItemCard card = V1Content.FindItem(id);
                Assert.IsNotNull(card, id);
                TharvokVisualSheet sheet = Load("items_" + card.Slot);
                Assert.IsNotNull(sheet.Find(id), id);
                items++;
            }

            Assert.AreEqual(370, pictures);
            Assert.AreEqual(100, items);
        }

        static TharvokVisualSheet Load(string group)
        {
            var sheet = Resources.Load<TharvokVisualSheet>("Umbral/Visual/" + group);
            Assert.IsNotNull(sheet, group);
            return sheet;
        }
    }
}
