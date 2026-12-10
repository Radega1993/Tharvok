using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Umbral.Application.BattleSession;
using Umbral.Application.Catalog;
using Umbral.Application.Progression;
using Umbral.Domain.Combat;

namespace Umbral.Tests.EditMode
{
    public sealed class Sprint4LayoutTests
    {
        [Test]
        public void Settings_ClampTextVolumeAndQuality()
        {
            Assert.AreEqual(0.8d, SettingsRules.ClampTextScale(0.1d), 0.001d);
            Assert.AreEqual(1.6d, SettingsRules.ClampTextScale(4d), 0.001d);
            Assert.AreEqual(1d, SettingsRules.ClampTextScale(double.NaN), 0.001d);
            Assert.AreEqual(1.2d, SettingsRules.ClampTextScale(1.2d), 0.001d);
            Assert.AreEqual(0d, SettingsRules.ClampVolume(-0.2d), 0.001d);
            Assert.AreEqual(1d, SettingsRules.ClampVolume(3d), 0.001d);
            Assert.AreEqual(0.6d, SettingsRules.NextVolume(1d), 0.001d);
            Assert.AreEqual(0.3d, SettingsRules.NextVolume(0.6d), 0.001d);
            Assert.AreEqual(0d, SettingsRules.NextVolume(0.3d), 0.001d);
            Assert.AreEqual(1d, SettingsRules.NextVolume(0d), 0.001d);
            Assert.AreEqual(0, SettingsRules.ClampQuality(-4));
            Assert.AreEqual(2, SettingsRules.ClampQuality(9));
        }

        [Test]
        public void Pass_FirstWave_PreviewsThreeRaiders()
        {
            bool loaded = CatalogLoader.TryLoad(new FileContentSource(DataDirectory()), out CatalogDocument document, out string error);
            Assert.IsTrue(loaded, error);
            RouteDefinition route = null;
            for (int i = 0; i < document.Routes.Count; i++)
            {
                if (document.Routes[i].Id == "pass")
                    route = document.Routes[i];
            }

            Assert.IsNotNull(route);
            var roster = new List<string> { "defender", "archer", "runemage" };
            var ranks = new Dictionary<string, int>
            {
                { "defender", 1 },
                { "archer", 1 },
                { "runemage", 1 }
            };
            BattleSimulation simulation = BattleCatalog.Create(document, "pass", route.Waves, roster, ranks, 1, "s4-preview");
            SpawnGroupSpec[] first = simulation.CopyNextWave();
            Assert.Greater(first.Length, 0);
            Assert.AreEqual("raider", first[0].EnemyId);
            Assert.AreEqual(3, first[0].Count);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            SpawnGroupSpec[] second = simulation.CopyNextWave();
            Assert.Greater(second.Length, 0);
            Assert.AreEqual("raider", second[0].EnemyId);
            Assert.AreEqual(4, second[0].Count);
        }

        static string DataDirectory()
        {
            return Path.Combine(UnityEngine.Application.dataPath, "Umbral/Resources/Umbral/Data");
        }
    }
}
