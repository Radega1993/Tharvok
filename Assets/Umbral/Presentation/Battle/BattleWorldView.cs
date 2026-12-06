using System.Collections.Generic;
using Umbral.Domain.Combat;
using Umbral.Infrastructure.UnityAdapters;
using UnityEngine;

namespace Umbral.Presentation.Battle
{
    /// <summary>
    /// Draws deployed units, enemies and the exact range circle. Combat numbers come from the simulation.
    /// </summary>
    public sealed class BattleWorldView : MonoBehaviour
    {
        const int ProjectileCap = 128;
        readonly Dictionary<int, SpriteRenderer> _units = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _enemies = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _health = new Dictionary<int, SpriteRenderer>();
        static Sprite _pixel;
        readonly List<LineRenderer> _slots = new List<LineRenderer>();
        readonly List<Projectile> _projectiles = new List<Projectile>();
        readonly Stack<Projectile> _freeProjectiles = new Stack<Projectile>();
        readonly HashSet<string> _warned = new HashSet<string>();
        LineRenderer _range;
        UmbralAssetCatalog _catalog;
        Material _lineMaterial;
        int _projectileCount;

        public float RangeRadius { get; private set; }
        public bool RangeVisible => _range != null && _range.enabled;

        public void Bind(UmbralAssetCatalog catalog)
        {
            _catalog = catalog;
            _lineMaterial = LineMaterial();
            _range = CreateRing("RangeIndicator", new Color(0.91f, 0.84f, 0.68f, 0.9f), 0.06f);
            _range.enabled = false;
        }

        public void ShowRange(double worldX, double worldY, double radius)
        {
            if (_range == null)
                return;
            RangeRadius = (float)radius;
            _range.enabled = radius > 0d;
            if (!_range.enabled)
                return;
            _range.transform.position = new Vector3((float)worldX, (float)worldY, 0f);
            WriteCircle(_range, (float)radius);
        }

        public void HideRange()
        {
            RangeRadius = 0f;
            if (_range != null)
                _range.enabled = false;
        }

        public void SetSlotHighlights(SlotSpec[] slots, bool visible)
        {
            EnsureSlots(slots);
            for (int i = 0; i < _slots.Count; i++)
            {
                bool show = visible && slots != null && i < slots.Length;
                _slots[i].enabled = show;
                if (!show)
                    continue;
                _slots[i].transform.position = new Vector3(slots[i].X + 0.5f, slots[i].Y + 0.5f, 0f);
                WriteCircle(_slots[i], 0.42f);
            }
        }

        public void SyncUnits(UnitView[] units)
        {
            var seen = new HashSet<int>();
            if (units != null)
            {
                for (int i = 0; i < units.Length; i++)
                {
                    UnitView view = units[i];
                    seen.Add(view.EntityId);
                    SpriteRenderer renderer = Take(_units, view.EntityId, "units", view.UnitId, "Units", 20);
                    if (renderer == null)
                        continue;
                    Place(renderer, view.WorldX, view.WorldY);
                }
            }

            ReleaseMissing(_units, seen);
        }

        public void SyncEnemies(EnemyView[] enemies)
        {
            var seen = new HashSet<int>();
            if (enemies != null)
            {
                for (int i = 0; i < enemies.Length; i++)
                {
                    EnemyView view = enemies[i];
                    seen.Add(view.EntityId);
                    SpriteRenderer renderer = Take(_enemies, view.EntityId, "enemies", view.EnemyId, "Units", 10);
                    if (renderer == null)
                        continue;
                    Place(renderer, view.WorldX, view.WorldY);
                    renderer.color = view.Air ? new Color(0.85f, 0.9f, 1f, 1f) : Color.white;
                    UpdateHealth(view, renderer);
                }
            }

            ReleaseMissing(_enemies, seen);
            ReleaseMissing(_health, seen);
        }

        void UpdateHealth(EnemyView view, SpriteRenderer body)
        {
            SpriteRenderer fill = TakeHealth(view.EntityId, body);
            if (fill == null)
                return;
            double max = view.MaxHp <= 0d ? 1d : view.MaxHp;
            float ratio = Mathf.Clamp01((float)(view.Hp / max));
            const float width = 0.78f;
            fill.transform.localScale = new Vector3(Mathf.Max(0.02f, width * ratio), 0.1f, 1f);
            fill.transform.localPosition = new Vector3((ratio - 1f) * width * 0.5f, fill.transform.localPosition.y, 0f);
            fill.color = ratio > 0.55f
                ? new Color(0.45f, 0.72f, 0.32f, 1f)
                : ratio > 0.25f
                    ? new Color(0.86f, 0.68f, 0.22f, 1f)
                    : new Color(0.75f, 0.22f, 0.16f, 1f);
        }

        SpriteRenderer TakeHealth(int id, SpriteRenderer body)
        {
            if (_health.TryGetValue(id, out SpriteRenderer existing) && existing != null)
                return existing;
            Sprite pixel = Pixel();
            if (pixel == null || body == null)
                return null;
            var root = new GameObject("Hp");
            root.transform.SetParent(body.transform, false);
            float top = 0.9f;
            if (body.sprite != null)
                top = (body.sprite.rect.height - body.sprite.pivot.y) / Mathf.Max(1f, body.sprite.pixelsPerUnit) + 0.08f;
            root.transform.localPosition = new Vector3(0f, top, 0f);
            var backObject = new GameObject("HpBack");
            backObject.transform.SetParent(root.transform, false);
            var back = backObject.AddComponent<SpriteRenderer>();
            back.sprite = pixel;
            back.color = new Color(0.12f, 0.05f, 0.04f, 0.95f);
            back.sortingLayerName = "FX";
            back.sortingOrder = 25;
            back.transform.localScale = new Vector3(0.86f, 0.16f, 1f);

            var fillObject = new GameObject("HpFill");
            fillObject.transform.SetParent(root.transform, false);
            var fill = fillObject.AddComponent<SpriteRenderer>();
            fill.sprite = pixel;
            fill.sortingLayerName = "FX";
            fill.sortingOrder = 26;
            fill.transform.localPosition = new Vector3(0f, 0f, 0f);
            _health.Add(id, fill);
            return fill;
        }

        static Sprite Pixel()
        {
            if (_pixel != null)
                return _pixel;
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Point;
            _pixel = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            return _pixel;
        }

        public void PlayAttack(BattleEvent attack)
        {
            if (_projectileCount >= ProjectileCap && _freeProjectiles.Count == 0)
                return;
            Projectile projectile = _freeProjectiles.Count > 0 ? _freeProjectiles.Pop() : CreateProjectile();
            projectile.From = new Vector3((float)attack.X, (float)attack.Y, 0f);
            projectile.To = new Vector3((float)attack.OtherX, (float)attack.OtherY, 0f);
            projectile.Life = 0.18f;
            projectile.Renderer.enabled = true;
            projectile.Renderer.transform.position = projectile.From;
            _projectiles.Add(projectile);
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime;
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _projectiles[i];
                projectile.Life -= step;
                float t = Mathf.Clamp01(1f - projectile.Life / 0.18f);
                projectile.Renderer.transform.position = Vector3.Lerp(projectile.From, projectile.To, t);
                if (projectile.Life > 0f)
                    continue;
                projectile.Renderer.enabled = false;
                _projectiles.RemoveAt(i);
                _freeProjectiles.Push(projectile);
            }
        }

        void EnsureSlots(SlotSpec[] slots)
        {
            int count = slots == null ? 0 : slots.Length;
            while (_slots.Count < count)
            {
                LineRenderer ring = CreateRing("SlotHighlight", new Color(0.86f, 0.62f, 0.28f, 0.95f), 0.05f);
                ring.gameObject.name = "Slot_" + slots[_slots.Count].Id;
                _slots.Add(ring);
            }
        }

        SpriteRenderer Take(Dictionary<int, SpriteRenderer> map, int id, string group, string spriteId, string layer, int order)
        {
            if (map.TryGetValue(id, out SpriteRenderer existing))
                return existing;
            Sprite sprite = _catalog != null ? _catalog.FindSprite(group, spriteId) : null;
            if (sprite == null)
            {
                string warning = group + "/" + spriteId;
                if (_warned.Add(warning))
                    Debug.LogWarning("Umbral sprite missing: " + warning + ". Using placeholder.");
                sprite = _catalog != null ? _catalog.Placeholder : null;
            }

            if (sprite == null)
                return null;
            var go = new GameObject(spriteId + "_" + id);
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = layer;
            renderer.sortingOrder = order;
            map.Add(id, renderer);
            return renderer;
        }

        static void Place(SpriteRenderer renderer, double worldX, double worldY)
        {
            Sprite sprite = renderer.sprite;
            float pivotY = sprite.pivot.y / Mathf.Max(1f, sprite.rect.height);
            float height = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
            float y = (float)worldY - (0.5f - pivotY) * height;
            renderer.transform.position = new Vector3((float)worldX, y, 0f);
        }

        static void ReleaseMissing(Dictionary<int, SpriteRenderer> map, HashSet<int> seen)
        {
            var drop = new List<int>();
            foreach (KeyValuePair<int, SpriteRenderer> pair in map)
            {
                if (!seen.Contains(pair.Key))
                    drop.Add(pair.Key);
            }

            for (int i = 0; i < drop.Count; i++)
            {
                if (map.TryGetValue(drop[i], out SpriteRenderer renderer) && renderer != null)
                    Destroy(renderer.gameObject);
                map.Remove(drop[i]);
            }
        }

        Projectile CreateProjectile()
        {
            _projectileCount++;
            var go = new GameObject("Projectile");
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = _catalog != null ? _catalog.FindSprite("fx", "hit") : null;
            if (renderer.sprite == null && _catalog != null)
                renderer.sprite = _catalog.Placeholder;
            renderer.sortingLayerName = "FX";
            renderer.sortingOrder = 30;
            renderer.color = new Color(0.95f, 0.86f, 0.55f, 1f);
            renderer.enabled = false;
            return new Projectile { Renderer = renderer };
        }

        LineRenderer CreateRing(string name, Color color, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 48;
            line.widthMultiplier = width;
            line.numCornerVertices = 2;
            line.material = _lineMaterial;
            line.startColor = color;
            line.endColor = color;
            line.sortingLayerName = "FX";
            line.sortingOrder = 5;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        static void WriteCircle(LineRenderer line, float radius)
        {
            int count = line.positionCount;
            for (int i = 0; i < count; i++)
            {
                float angle = (Mathf.PI * 2f * i) / count;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
        }

        static Material LineMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            return shader == null ? null : new Material(shader);
        }

        sealed class Projectile
        {
            public SpriteRenderer Renderer;
            public Vector3 From;
            public Vector3 To;
            public float Life;
        }
    }
}
