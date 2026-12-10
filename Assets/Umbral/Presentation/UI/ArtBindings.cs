using System.Collections.Generic;
using Umbral.Application.Content;
using Umbral.Domain.Content;
using Umbral.Infrastructure.UnityAdapters;
using UnityEngine;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// Loads one visual group at a time. A missing picture stays empty.
    /// It is never replaced with another race or with the old unit art.
    /// </summary>
    public static class ArtBindings
    {
        const string ResourcePrefix = "Umbral/Visual/";
        static readonly Dictionary<string, TharvokVisualSheet> Sheets = new Dictionary<string, TharvokVisualSheet>();

        public static Sprite Character(string raceId, int level, string classId, string specializationId)
        {
            if (string.IsNullOrEmpty(raceId))
                return null;
            string variant = VisualVariant.Id(level, classId, specializationId);
            if (variant == VisualVariant.Base)
                return Find(raceId + "_base", VisualVariant.Base);
            if (!string.IsNullOrEmpty(specializationId) && variant == specializationId)
            {
                if (V1Content.IsLoaded)
                {
                    ClassCard branch = V1Content.FindClass(specializationId);
                    if (branch == null || branch.Numbers.ParentId != classId)
                        return null;
                }

                return Find(raceId + "_rank2", variant);
            }
            return Find(raceId + "_rank1", variant);
        }

        public static Sprite Preview(string raceId, int level, string classId, string specializationId)
        {
            Sprite sprite = Character(raceId, level, classId, specializationId);
            return sprite != null ? sprite : Body(raceId);
        }

        public static Sprite Body(string raceId)
        {
            return Character(raceId, 1, string.Empty, string.Empty);
        }

        public static Sprite Portrait(string raceId)
        {
            return Body(raceId);
        }

        public static Sprite ItemIcon(string itemId)
        {
            itemId = V1Content.Alias(itemId);
            if (string.IsNullOrEmpty(itemId))
                return null;
            return Find(ItemGroup(itemId), itemId);
        }

        public static Sprite Enemy(string enemyId)
        {
            UmbralAssetCatalog catalog = ArtSkin.Catalog;
            if (catalog == null)
                return null;
            return catalog.FindSprite("enemies", enemyId);
        }

        public static Sprite Route(string routeId)
        {
            UmbralAssetCatalog catalog = ArtSkin.Catalog;
            if (catalog == null)
                return null;
            return catalog.FindSprite("terrain", routeId);
        }

        public static void Stamp(Component host, Sprite sprite, float size)
        {
            if (host == null || sprite == null)
                return;
            Transform existing = host.transform.Find("Visual");
            GameObject go = existing != null ? existing.gameObject : new GameObject("Visual", typeof(RectTransform));
            if (existing == null)
                go.transform.SetParent(host.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = new Vector2(8f, 0f);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            if (image == null)
                image = go.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        static Sprite Find(string group, string id)
        {
            TharvokVisualSheet sheet = Sheet(group);
            return sheet == null ? null : sheet.Find(id);
        }

        static TharvokVisualSheet Sheet(string group)
        {
            if (string.IsNullOrEmpty(group))
                return null;
            if (Sheets.TryGetValue(group, out TharvokVisualSheet cached) && cached != null)
                return cached;
            var loaded = Resources.Load<TharvokVisualSheet>(ResourcePrefix + group);
            if (loaded != null)
                Sheets[group] = loaded;
            return loaded;
        }

        static string ItemGroup(string itemId)
        {
            if (V1Content.IsLoaded)
            {
                ItemCard card = V1Content.FindItem(itemId);
                if (card != null && !string.IsNullOrEmpty(card.Slot))
                    return "items_" + card.Slot;
            }

            if (itemId.Length == 4 && itemId[0] == 'I' && int.TryParse(itemId.Substring(1), out int number))
            {
                if (number >= 83)
                    return "items_accessory";
                if (number >= 63)
                    return "items_armor";
            }

            return "items_weapon";
        }
    }
}
