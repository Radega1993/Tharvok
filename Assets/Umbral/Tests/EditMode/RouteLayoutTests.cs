using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Umbral.Application.Catalog;
using Umbral.Application.Content;
using Umbral.Domain.Combat;
using UnityEngine;

namespace Umbral.Tests.EditMode
{
    public sealed class RouteLayoutTests
    {
        [Test]
        public void PaintedRoutes_KeepSixteenPads_AndTheGivenRoad()
        {
            string path = Path.Combine(UnityEngine.Application.dataPath, "Umbral/Resources/Umbral/Data/route_layouts_v1_3.json");
            Assert.IsTrue(RouteLayout.TryLoad(File.ReadAllText(path), out string error), error);
            Expect("pass", 61.2d, 61.4d);
            Expect("forest", 55.9d, 56.2d);
            Expect("ridge", 60.9d, 61.2d);
        }

        [Test]
        public void PrototypeRoutes_StayOnTheFifteenWaveFixture()
        {
            string path = Path.Combine(UnityEngine.Application.dataPath, "Umbral/Resources/Umbral/Data/routes.json");
            var source = new FileContentSource(Path.GetDirectoryName(path));
            Assert.IsTrue(CatalogLoader.TryLoad(source, out CatalogDocument catalog, out string error), error);
            RouteDefinition pass = null;
            for (int i = 0; i < catalog.Routes.Count; i++)
            {
                if (catalog.Routes[i].Id == "pass")
                    pass = catalog.Routes[i];
            }

            Assert.IsNotNull(pass);
            Assert.AreEqual(15, pass.Waves.Count);
            Assert.AreEqual(6, pass.Path.Count);
            Assert.AreEqual(0, pass.Path[0].X);
            Assert.AreEqual(3, pass.Path[0].Y);
            Assert.AreEqual(10, pass.Slots.Count);
        }

        [Test]
        public void WorldCourse_FollowsTheSamples_WithoutTheTileCenterOffset()
        {
            var course = new PathCourse(new[] { 0d, 2d, 2d }, new[] { 1d, 1d, 4d });
            Assert.AreEqual(5d, course.Length, 0.001d);
            course.Sample(0d, out double x, out double y);
            Assert.AreEqual(0d, x, 0.001d);
            Assert.AreEqual(1d, y, 0.001d);
            course.Sample(3d, out x, out y);
            Assert.AreEqual(2d, x, 0.001d);
            Assert.AreEqual(2d, y, 0.001d);
        }

        static void Expect(string id, double minLength, double maxLength)
        {
            PaintedRoute route = RouteLayout.Find(id);
            Assert.IsNotNull(route, id);
            Assert.AreEqual(16, route.SlotX.Length);
            var seen = new HashSet<string>();
            var prototype = new RouteDefinition();
            for (int i = 0; i < 10; i++)
                prototype.Slots.Add(new SlotDefinition { Id = "p" + (i + 1).ToString("00") });
            var slots = RouteLayout.SlotsFor(prototype, route);
            Assert.AreEqual("p01", slots[0].Id);
            Assert.AreEqual("p10", slots[9].Id);
            Assert.AreEqual("p11", slots[10].Id);
            for (int i = 0; i < slots.Length; i++)
            {
                Assert.IsTrue(seen.Add(slots[i].Id), slots[i].Id);
                double worldX = slots[i].X + 0.5d;
                double worldY = slots[i].Y + 0.5d;
                Assert.Greater(worldX, 0d);
                Assert.Less(worldX, 24d);
                Assert.Greater(worldY, 0d);
                Assert.Less(worldY, 16d);
            }

            var course = new PathCourse(route.X, route.Y);
            Assert.Greater(course.Length, minLength);
            Assert.Less(course.Length, maxLength);
            course.Sample(0d, out double startX, out double startY);
            Assert.AreEqual(route.X[0], startX, 0.001d);
            Assert.AreEqual(route.Y[0], startY, 0.001d);
            course.Sample(course.Length, out double endX, out double endY);
            Assert.AreEqual(route.X[route.X.Length - 1], endX, 0.001d);
            Assert.AreEqual(route.Y[route.Y.Length - 1], endY, 0.001d);
            for (int i = 0; i < route.X.Length; i++)
            {
                Assert.GreaterOrEqual(route.X[i], 0d);
                Assert.LessOrEqual(route.X[i], 24d);
                Assert.GreaterOrEqual(route.Y[i], 0d);
                Assert.LessOrEqual(route.Y[i], 16d);
            }
        }
    }
}
