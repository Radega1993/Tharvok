using System.Collections.Generic;
using Umbral.Application.Catalog;
using Umbral.Infrastructure.UnityAdapters;
using UnityEngine;

namespace Umbral.Presentation.Battle
{
    /// <summary>
    /// Draws the authoritative waypoint path and fixed slots. Art does not define the route.
    /// </summary>
    public sealed class BattleMapView : MonoBehaviour
    {
        readonly HashSet<string> _warned = new HashSet<string>();

        public void Build(RouteDefinition route, UmbralAssetCatalog catalog)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
            if (route == null || catalog == null)
                return;

            var path = new HashSet<long>();
            for (int i = 0; i < route.Path.Count - 1; i++)
            {
                var a = route.Path[i];
                var b = route.Path[i + 1];
                int x0 = Mathf.Min(a.X, b.X);
                int x1 = Mathf.Max(a.X, b.X);
                int y0 = Mathf.Min(a.Y, b.Y);
                int y1 = Mathf.Max(a.Y, b.Y);
                for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    path.Add(((long)x << 32) | (uint)y);
            }

            string groundId = string.IsNullOrEmpty(route.Terrain) ? "grass" : route.Terrain;
            for (int y = 0; y < route.Height; y++)
            for (int x = 0; x < route.Width; x++)
            {
                long key = ((long)x << 32) | (uint)y;
                string tile = path.Contains(key) ? "dirt" : groundId;
                Place("terrain", tile, catalog, new Vector2(x + 0.5f, y + 0.5f), "Ground", 0);
            }

            if (route.Path.Count > 0)
            {
                var exit = route.Path[route.Path.Count - 1];
                Place("terrain", "gate", catalog, CellCenter(exit.X, exit.Y), "Props", 2);
            }

            for (int i = 0; i < route.Slots.Count; i++)
            {
                var slot = route.Slots[i];
                Place("terrain", "platform", catalog, CellCenter(slot.X, slot.Y), "Props", 1);
            }
        }

        static Vector2 CellCenter(int x, int y)
        {
            return new Vector2(x + 0.5f, y + 0.5f);
        }

        void Place(string group, string id, UmbralAssetCatalog catalog, Vector2 cellCenter, string layer, int order)
        {
            var sprite = catalog.FindSprite(group, id);
            if (sprite == null)
            {
                string warning = group + "/" + id;
                if (_warned.Add(warning))
                    Debug.LogWarning("Umbral sprite missing: " + warning + ". Using placeholder.");
                sprite = catalog.Placeholder;
            }

            if (sprite == null)
                return;

            var go = new GameObject(id);
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = layer;
            renderer.sortingOrder = order;
            float pivotY = sprite.pivot.y / Mathf.Max(1f, sprite.rect.height);
            float height = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
            float y = cellCenter.y - (0.5f - pivotY) * height;
            go.transform.position = new Vector3(cellCenter.x, y, 0f);
        }
    }
}
