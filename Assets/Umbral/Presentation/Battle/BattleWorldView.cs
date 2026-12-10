using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Umbral.Application.Progression;
using Umbral.Domain.Combat;
using Umbral.Infrastructure.UnityAdapters;
using Umbral.Presentation.UI;
using UnityEngine;

namespace Umbral.Presentation.Battle
{
    /// <summary>
    /// Draws deployed units, enemies and the exact range circle. Combat numbers come from the simulation.
    /// </summary>
    public sealed class BattleWorldView : MonoBehaviour
    {
        const int ProjectileCap = 128;
        const float ShotSize = 1.15f;
        const float HitSize = 1.65f;
        readonly Dictionary<int, SpriteRenderer> _units = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _enemies = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, double> _enemyDistance = new Dictionary<int, double>();
        readonly Dictionary<int, float> _flashUntil = new Dictionary<int, float>();
        readonly Dictionary<int, SpriteRenderer> _health = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, float> _facing = new Dictionary<int, float>();
        static Sprite _pixel;
        readonly List<LineRenderer> _slots = new List<LineRenderer>();
        readonly List<Projectile> _projectiles = new List<Projectile>();
        readonly List<Burst> _bursts = new List<Burst>();
        readonly List<Floater> _numbers = new List<Floater>();
        readonly Stack<Burst> _freeBursts = new Stack<Burst>();
        readonly Stack<Projectile> _freeProjectiles = new Stack<Projectile>();
        readonly HashSet<string> _warned = new HashSet<string>();
        LineRenderer _range;
        UmbralAssetCatalog _catalog;
        Material _lineMaterial;
        int _projectileCount;
        int _dragId = -1;
        Vector3 _dragPos;

        public bool ReduceVfx { get; set; }
        public int ActiveProjectiles => _projectiles.Count;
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
                _slots[i].transform.position = new Vector3((float)slots[i].X + 0.5f, (float)slots[i].Y + 0.5f, 0f);
                WriteCircle(_slots[i], 0.42f);
            }
        }

        public void DragUnit(int entityId, float worldX, float worldY)
        {
            _dragId = entityId;
            _dragPos = new Vector3(worldX, worldY, 0f);
        }

        public void ClearDrag()
        {
            _dragId = -1;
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
                    int tier = view.Tier < 1 ? 1 : view.Tier > 3 ? 3 : view.Tier;
                    SpriteRenderer renderer = Take(_units, view.EntityId, "units", view.UnitId + "_t" + tier, "Units", 20);
                    if (renderer == null)
                        continue;
                    Sprite hero = HeroBody(view);
                    if (hero != null)
                        FitHero(renderer, hero);
                    else
                        UseSprite(renderer, "units", view.UnitId + "_t" + tier, view.UnitId);
                    Place(renderer, view.WorldX, view.WorldY);
                    if (view.EntityId == _dragId)
                    {
                        renderer.transform.position = _dragPos + new Vector3(0f, 0.22f, 0f);
                        renderer.sortingOrder = 200;
                        renderer.transform.localScale *= 1.12f;
                    }
                    else
                    {
                        renderer.sortingOrder = 80 - Mathf.RoundToInt((float)view.WorldY * 3f);
                        renderer.transform.position += new Vector3(0f, Mathf.Sin(Time.unscaledTime * 2.1f + view.EntityId) * 0.025f, 0f);
                    }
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
                    UseSprite(renderer, "enemies", view.EnemyId, null);
                    Face(renderer, view.EntityId, view.WorldX);
                    Place(renderer, view.WorldX, view.WorldY);
                    if (!ReduceVfx && _enemyDistance.TryGetValue(view.EntityId, out double previous) && view.Distance > previous + 0.0001d)
                        renderer.transform.position += new Vector3(0f, Mathf.Sin((float)view.Distance * 4f * Mathf.PI) * 0.03f, 0f);
                    _enemyDistance[view.EntityId] = view.Distance;
                    if (_flashUntil.TryGetValue(view.EntityId, out float until) && Time.unscaledTime < until)
                        renderer.color = new Color(1f, 0.86f, 0.72f, 1f);
                    renderer.sortingOrder = 60 - Mathf.RoundToInt((float)view.WorldY * 3f);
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
            PlayAttack(attack, null);
        }

        public void PlayAttack(BattleEvent attack, string style)
        {
            if (ReduceVfx)
                return;
            if (string.IsNullOrEmpty(style))
                style = "projectile";
            if (style == "aura")
            {
                SpawnBurst((float)attack.X, (float)attack.Y, "aura");
                return;
            }

            if (_projectileCount >= ProjectileCap && _freeProjectiles.Count == 0)
                return;
            Projectile projectile = _freeProjectiles.Count > 0 ? _freeProjectiles.Pop() : CreateProjectile();
            projectile.Family = style;
            projectile.Size = ShotSize;
            projectile.From = new Vector3((float)attack.X, (float)attack.Y, 0f);
            projectile.To = new Vector3((float)attack.OtherX, (float)attack.OtherY, 0f);
            projectile.Life = 0.34f;
            projectile.Duration = 0.34f;
            FaceShot(projectile.Renderer, projectile.From, projectile.To);
            ApplyFrame(projectile.Renderer, style, 0, projectile.Size);
            projectile.Renderer.enabled = true;
            projectile.Renderer.transform.position = projectile.From;
            _projectiles.Add(projectile);
        }

        public void PlayMark(float x, float y, string family)
        {
            if (ReduceVfx || string.IsNullOrEmpty(family))
                return;
            SpawnBurst(x, y, family);
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime;
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _projectiles[i];
                projectile.Life -= step;
                float duration = projectile.Duration > 0.01f ? projectile.Duration : 0.22f;
                float t = Mathf.Clamp01(1f - projectile.Life / duration);
                projectile.Renderer.transform.position = Vector3.Lerp(projectile.From, projectile.To, t);
                ApplyFrame(projectile.Renderer, projectile.Family, (int)(t * 7f), projectile.Size);
                if (projectile.Life > 0f)
                    continue;
                SpawnBurst(projectile.To.x, projectile.To.y, Landing(projectile.Family));
                projectile.Renderer.enabled = false;
                _projectiles.RemoveAt(i);
                _freeProjectiles.Push(projectile);
            }

            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                Burst burst = _bursts[i];
                burst.Life -= step;
                float duration = burst.Duration > 0.01f ? burst.Duration : 0.28f;
                float t = Mathf.Clamp01(1f - burst.Life / duration);
                ApplyFrame(burst.Renderer, burst.Family, (int)(t * 7f), burst.Size);
                if (burst.Life > 0f)
                    continue;
                burst.Renderer.enabled = false;
                _bursts.RemoveAt(i);
                _freeBursts.Push(burst);
            }

            for (int i = _numbers.Count - 1; i >= 0; i--)
            {
                Floater number = _numbers[i];
                if (number.Label == null)
                {
                    _numbers.RemoveAt(i);
                    continue;
                }

                float age = Time.unscaledTime - number.Born;
                if (age >= 0.7f)
                {
                    Destroy(number.Label.gameObject);
                    _numbers.RemoveAt(i);
                    continue;
                }

                number.Label.transform.position = new Vector3(number.X, number.Y + age * 1.1f, 0f);
                Color color = number.Label.color;
                color.a = 1f - age / 0.7f;
                number.Label.color = color;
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

        void UseSprite(SpriteRenderer renderer, string group, string id, string fallback)
        {
            if (renderer == null || _catalog == null)
                return;
            Sprite sprite = _catalog.FindSprite(group, id);
            if (sprite == null && !string.IsNullOrEmpty(fallback))
                sprite = _catalog.FindSprite(group, fallback);
            if (sprite != null)
            {
                renderer.sprite = sprite;
                renderer.color = Color.white;
                float scale = VisualScale(id);
                renderer.transform.localScale = new Vector3(scale, scale, 1f);
                return;
            }

            if (_pixel == null)
            {
                var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var fill = new Color[16];
                for (int i = 0; i < fill.Length; i++)
                    fill[i] = Color.white;
                texture.SetPixels(fill);
                texture.Apply();
                _pixel = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            }

            renderer.sprite = _pixel;
            renderer.color = PlaceholderTint(id);
            renderer.transform.localScale = new Vector3(0.45f, 0.7f, 1f);
        }

        public void FlashEnemy(int entityId)
        {
            if (ReduceVfx || entityId <= 0)
                return;
            _flashUntil[entityId] = Time.unscaledTime + 0.1f;
        }

        public void FloatDamage(double x, double y, double amount, string token)
        {
            if (ReduceVfx || amount <= 0.05d)
                return;
            while (_numbers.Count >= 24)
            {
                if (_numbers[0].Label != null)
                    Destroy(_numbers[0].Label.gameObject);
                _numbers.RemoveAt(0);
            }

            var host = new GameObject("DamageNumber");
            host.transform.SetParent(transform, false);
            var label = host.AddComponent<TextMeshPro>();
            TMP_FontAsset font = UiFactory.FindFont();
            if (font != null)
                label.font = font;
            label.fontSize = 5f;
            label.alignment = TextAlignmentOptions.Center;
            label.text = amount.ToString("0.#", CultureInfo.InvariantCulture);
            label.color = NumberColor(token);
            label.rectTransform.sizeDelta = new Vector2(4f, 2f);
            host.transform.localScale = new Vector3(0.12f, 0.12f, 1f);
            if (label.renderer != null)
                label.renderer.sortingOrder = 80;
            float px = (float)x;
            float py = (float)y + 0.35f;
            host.transform.position = new Vector3(px, py, 0f);
            _numbers.Add(new Floater { Label = label, Born = Time.unscaledTime, X = px, Y = py });
        }

        static Color NumberColor(string token)
        {
            if (token == "execute")
                return new Color(0.95f, 0.78f, 0.28f, 1f);
            if (token == "dot")
                return new Color(0.45f, 0.82f, 0.38f, 1f);
            if (token == "splash")
                return new Color(0.95f, 0.55f, 0.28f, 1f);
            return new Color(0.96f, 0.93f, 0.84f, 1f);
        }

        static Sprite HeroBody(UnitView view)
        {
            if (string.IsNullOrEmpty(view.Token) || !view.Token.StartsWith("hero:", System.StringComparison.Ordinal))
                return null;
            RecruitedHero hero = TavernBook.FindHero(ProfileService.Profile, view.Token.Substring(5));
            if (hero == null)
                return null;
            return ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId);
        }

        static void FitHero(SpriteRenderer renderer, Sprite sprite)
        {
            renderer.sprite = sprite;
            renderer.color = Color.white;
            float height = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
            float scale = height > 0.01f ? 2.25f / height : 1f;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        static float VisualScale(string id)
        {
            if (id == "brood_spawn")
                return 0.48f;
            if (id == "fanal_spawn")
                return 0.55f;
            if (id != null && id.StartsWith("mini_", System.StringComparison.Ordinal))
                return 0.92f;
            if (id == "siege" || id == "siege_enraged" || id == "boss_fanal" || id == "boss_basalt" || id == "boss_basalt_air")
                return 1.15f;
            return 1f;
        }

        static Color PlaceholderTint(string id)
        {
            int hash = 0;
            if (id != null)
            {
                for (int i = 0; i < id.Length; i++)
                    hash = hash * 31 + id[i];
            }

            float hue = (hash & 255) / 255f;
            return Color.HSVToRGB(hue, 0.45f, 0.85f);
        }

        void Face(SpriteRenderer renderer, int id, double worldX)
        {
            float x = (float)worldX;
            if (_facing.TryGetValue(id, out float previous))
            {
                if (x < previous - 0.002f)
                    renderer.flipX = true;
                else if (x > previous + 0.002f)
                    renderer.flipX = false;
            }

            _facing[id] = x;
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
            renderer.sprite = _catalog != null ? _catalog.FindSprite("fx", "projectile_00") : null;
            if (renderer.sprite == null && _catalog != null)
                renderer.sprite = _catalog.FindSprite("fx", "hit");
            if (renderer.sprite == null && _catalog != null)
                renderer.sprite = _catalog.Placeholder;
            if (renderer.sprite != null)
            {
                float width = renderer.sprite.rect.width / Mathf.Max(1f, renderer.sprite.pixelsPerUnit);
                float scale = 0.42f / Mathf.Max(0.05f, width);
                renderer.transform.localScale = new Vector3(scale, scale, 1f);
            }
            renderer.sortingLayerName = "FX";
            renderer.sortingOrder = 30;
            renderer.color = new Color(0.95f, 0.86f, 0.55f, 1f);
            renderer.enabled = false;
            return new Projectile { Renderer = renderer };
        }

        void SpawnBurst(float x, float y, string family)
        {
            if (string.IsNullOrEmpty(family))
                family = "impact";
            Burst burst = _freeBursts.Count > 0 ? _freeBursts.Pop() : CreateBurst();
            burst.Family = family;
            burst.Size = HitSize;
            burst.Life = 0.42f;
            burst.Duration = 0.42f;
            burst.Renderer.transform.position = new Vector3(x, y, 0f);
            ApplyFrame(burst.Renderer, family, 0, burst.Size);
            burst.Renderer.enabled = true;
            _bursts.Add(burst);
        }

        Burst CreateBurst()
        {
            var go = new GameObject("AttackBurst");
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingLayerName = "FX";
            renderer.sortingOrder = 32;
            renderer.enabled = false;
            return new Burst { Renderer = renderer };
        }

        void ApplyFrame(SpriteRenderer renderer, string family, int frame, float worldSize)
        {
            if (renderer == null || _catalog == null)
                return;
            if (frame < 0)
                frame = 0;
            if (frame > 7)
                frame = 7;
            string id = family + "_" + frame.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
            Sprite sprite = _catalog.FindSprite("fx", id);
            if (sprite == null)
                sprite = _catalog.FindSprite("fx", family);
            if (sprite == null)
                sprite = _catalog.FindSprite("fx", "impact_00");
            if (sprite == null)
                return;
            renderer.sprite = sprite;
            renderer.color = Color.white;
            float width = sprite.rect.width / Mathf.Max(1f, sprite.pixelsPerUnit);
            float scale = worldSize / Mathf.Max(0.05f, width);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        static string Landing(string style)
        {
            if (string.IsNullOrEmpty(style) || style == "projectile")
                return "impact";
            return style;
        }

        static void FaceShot(SpriteRenderer renderer, Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            if (delta.sqrMagnitude < 0.0001f)
                return;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            renderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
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
            public float Duration;
            public string Family;
            public float Size;
        }

        sealed class Burst
        {
            public SpriteRenderer Renderer;
            public float Life;
            public float Duration;
            public string Family;
            public float Size;
        }

        sealed class Floater
        {
            public TextMeshPro Label;
            public float Born;
            public float X;
            public float Y;
        }
    }
}
