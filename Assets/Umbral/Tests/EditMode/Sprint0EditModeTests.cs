using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using Umbral.Application.Catalog;
using Umbral.Domain;
using UnityEngine;

namespace Umbral.Tests.EditMode
{
    public sealed class Sprint0EditModeTests
    {
        [Test]
        public void SecondsToTicks_UsesCeilingAt20Hz()
        {
            Assert.AreEqual(20, TimeQuantizer.TickHz);
            Assert.AreEqual(0, TimeQuantizer.SecondsToTicks(0d));
            Assert.AreEqual(0, TimeQuantizer.SecondsToTicks(-2d));
            Assert.AreEqual(20, TimeQuantizer.SecondsToTicks(1d));
            Assert.AreEqual(15, TimeQuantizer.SecondsToTicks(0.72d));
            Assert.AreEqual(1, TimeQuantizer.SecondsToTicks(0.01d));
        }

        [Test]
        public void SeedCatalog_IsValid()
        {
            var report = ValidateSeed();
            Assert.IsTrue(report.IsValid, string.Join("\n", report.Errors));
            Assert.AreEqual(12, Load().Units.Count);
            Assert.AreEqual(7, Load().Enemies.Count);
            Assert.AreEqual(3, Load().Routes.Count);
        }

        [Test]
        public void SlotOnPath_IsRejected()
        {
            var document = Load();
            var route = document.Routes[0];
            route.Slots[0].X = route.Path[0].X;
            route.Slots[0].Y = route.Path[0].Y;
            var report = CatalogValidator.Validate(document, Presence());
            Assert.IsFalse(report.IsValid);
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < report.Errors.Count; i++)
                text.AppendLine(report.Errors[i]);
            StringAssert.Contains("blocks the path", text.ToString());
        }

        [Test]
        public void MissingSprite_IsRejected()
        {
            var document = Load();
            document.Units[0].Sprite = "does_not_exist";
            var report = CatalogValidator.Validate(document, Presence());
            Assert.IsFalse(report.IsValid);
        }

        static CatalogReport ValidateSeed()
        {
            return CatalogValidator.Validate(Load(), Presence());
        }

        static CatalogDocument Load()
        {
            string data = Path.Combine(UnityEngine.Application.dataPath, "Umbral/Resources/Umbral/Data");
            Assert.IsTrue(new FileContentSource(data).TryRead("units", out _, out _), "Seed JSON is not on disk.");
            bool loaded = CatalogLoader.TryLoad(new FileContentSource(data), out var document, out string error);
            Assert.IsTrue(loaded, error);
            return document;
        }

        static AssetPresence Presence()
        {
            string project = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string art = Path.Combine(project, "Assets/Umbral/Art");
            var presence = new AssetPresence { RequireFiles = true };
            AddStems(presence.UnitSprites, Path.Combine(art, "Units"));
            AddStems(presence.EnemySprites, Path.Combine(art, "Enemies"));
            AddNames(presence.Portraits, Path.Combine(project, "SourceArt/Portraits"));
            string audioDir = Path.Combine(project, "Assets/Umbral/Audio");
            if (Directory.Exists(audioDir))
            {
                string[] files = Directory.GetFiles(audioDir, "*.wav");
                for (int i = 0; i < files.Length; i++)
                {
                    string id = Path.GetFileNameWithoutExtension(files[i]);
                    presence.AudioIds.Add(id);
                    if (!WavProbe.IsPcmMono48k16(File.ReadAllBytes(files[i]), out string wavError))
                        presence.AudioErrors[id] = wavError;
                }
            }

            return presence;
        }

        static void AddStems(HashSet<string> target, string directory)
        {
            if (!Directory.Exists(directory))
                return;
            string[] files = Directory.GetFiles(directory, "*.png");
            for (int i = 0; i < files.Length; i++)
                target.Add(Path.GetFileNameWithoutExtension(files[i]));
        }

        static void AddNames(HashSet<string> target, string directory)
        {
            if (!Directory.Exists(directory))
                return;
            string[] files = Directory.GetFiles(directory, "*.png");
            for (int i = 0; i < files.Length; i++)
                target.Add(Path.GetFileName(files[i]));
        }
    }
}
