using System;
using System.Collections.Generic;
using System.Globalization;
using Umbral.Application.Catalog;
using Umbral.Domain.Combat;

namespace Umbral.Application.Content
{
    /// <summary>
    /// Painted 24×16 roads. The prototype routes.json path stays for the golden fixture.
    /// </summary>
    public static class RouteLayout
    {
        public const string ContentVersion = "THARVOK_maps_003";

        static readonly Dictionary<string, PaintedRoute> Routes = new Dictionary<string, PaintedRoute>();

        public static bool IsLoaded { get; private set; }

        public static bool TryLoad(string json, out string error)
        {
            IsLoaded = false;
            Routes.Clear();
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "empty layout";
                return false;
            }

            JsonNode root;
            try
            {
                root = JsonParser.Parse(json);
            }
            catch (FormatException ex)
            {
                error = ex.Message;
                return false;
            }

            JsonNode list = root.Get("routes");
            if (list == null || list.Kind != JsonKind.Array || list.Array == null || list.Array.Count == 0)
            {
                error = "routes";
                return false;
            }

            for (int i = 0; i < list.Array.Count; i++)
            {
                PaintedRoute route = Read(list.Array[i], out error);
                if (route == null)
                    return false;
                Routes[route.Id] = route;
            }

            if (!Routes.ContainsKey("pass") || !Routes.ContainsKey("forest") || !Routes.ContainsKey("ridge"))
            {
                error = "missing route";
                return false;
            }

            IsLoaded = true;
            error = null;
            return true;
        }

        public static PaintedRoute Find(string routeId)
        {
            if (string.IsNullOrEmpty(routeId) || !Routes.TryGetValue(routeId, out PaintedRoute route))
                return null;
            return route;
        }

        public static SlotSpec[] SlotsFor(RouteDefinition prototype, PaintedRoute painted)
        {
            if (painted == null)
                return null;
            var slots = new SlotSpec[painted.SlotX.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                string id = prototype != null && prototype.Slots != null && i < prototype.Slots.Count
                    ? prototype.Slots[i].Id
                    : "p" + (i + 1).ToString("00", CultureInfo.InvariantCulture);
                slots[i] = new SlotSpec
                {
                    Id = id,
                    X = painted.SlotX[i] - 0.5d,
                    Y = painted.SlotY[i] - 0.5d
                };
            }

            return slots;
        }

        static PaintedRoute Read(JsonNode node, out string error)
        {
            error = null;
            if (node == null || node.Kind != JsonKind.Object)
            {
                error = "route";
                return null;
            }

            string id = Text(node, "routeId");
            JsonNode points = node.Get("pathPoints");
            JsonNode slots = node.Get("slots");
            if (string.IsNullOrEmpty(id) || points == null || points.Array == null || points.Array.Count < 2
                || slots == null || slots.Array == null || slots.Array.Count != 16)
            {
                error = id + " layout";
                return null;
            }

            var route = new PaintedRoute
            {
                Id = id,
                X = new double[points.Array.Count],
                Y = new double[points.Array.Count],
                SlotX = new double[16],
                SlotY = new double[16]
            };
            for (int i = 0; i < points.Array.Count; i++)
            {
                JsonNode point = points.Array[i];
                route.X[i] = Num(point, "x");
                route.Y[i] = Num(point, "y");
            }

            for (int i = 0; i < 16; i++)
            {
                JsonNode position = slots.Array[i] == null ? null : slots.Array[i].Get("position");
                route.SlotX[i] = Num(position, "x");
                route.SlotY[i] = Num(position, "y");
            }

            return route;
        }

        static string Text(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.String ? child.String : string.Empty;
        }

        static double Num(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.Number ? child.Number : 0d;
        }
    }

    public sealed class PaintedRoute
    {
        public string Id;
        public double[] X;
        public double[] Y;
        public double[] SlotX;
        public double[] SlotY;
    }
}
