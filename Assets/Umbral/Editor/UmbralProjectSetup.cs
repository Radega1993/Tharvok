using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using Umbral.Application.Catalog;
using Umbral.Infrastructure.UnityAdapters;
using Umbral.Presentation.Battle;
using Umbral.Presentation.Bootstrap;
using Umbral.Presentation.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Umbral.EditorTools
{
    [InitializeOnLoad]
    public static class UmbralProjectSetup
    {
        const string DoneKey = "Umbral.Setup.Done";
        const string TriesKey = "Umbral.Setup.Tries";
        const string PanelPath = "Assets/Umbral/Art/UI/_panel.png";
        const string CatalogPath = "Assets/Umbral/Resources/Umbral/UmbralAssetCatalog.asset";
        const string TmpPackageName = "TMP Essential Resources";

        static readonly string[] PropNames = { "platform", "gate", "tree", "rock", "crate", "bridge" };
        static readonly string[] SortingLayers = { "Ground", "Road", "Props", "Units", "FX" };

        static UmbralProjectSetup()
        {
            if (UnityEngine.Application.isBatchMode)
                return;
            EditorApplication.delayCall += TryRun;
        }

        public static void RunBatch()
        {
            if (!HasTmpFont())
            {
                string package = FindTmpPackage();
                if (string.IsNullOrEmpty(package))
                    throw new InvalidOperationException("TMP Essential Resources package was not found.");
                AssetDatabase.ImportPackage(package, false);
                AssetDatabase.Refresh();
            }

            if (!HasTmpFont())
                throw new InvalidOperationException("TMP font is missing after importing essentials.");
            Run();
            UnityEngine.Debug.Log("[Umbral] Project setup finished.");
        }

        [MenuItem("Umbral/Setup/Apply Project Setup")]
        public static void RunFromMenu()
        {
            SessionState.EraseBool(DoneKey);
            SessionState.SetInt(TriesKey, 0);
            TryRun();
        }

        static void TryRun()
        {
            if (SessionState.GetBool(DoneKey, false))
                return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += TryRun;
                return;
            }

            int tries = SessionState.GetInt(TriesKey, 0);
            if (tries > 8)
            {
                Debug.LogError("[Umbral] Project setup stopped after repeated attempts.");
                return;
            }

            SessionState.SetInt(TriesKey, tries + 1);
            if (!HasTmpFont())
            {
                ImportTmpEssentials();
                return;
            }

            try
            {
                Run();
                SessionState.SetBool(DoneKey, true);
                Debug.Log("[Umbral] Project setup finished.");
                UmbralMcpConnect.Queue();
            }
            catch (Exception exception)
            {
                Debug.LogError("[Umbral] Project setup failed: " + exception);
                EditorApplication.delayCall += TryRun;
            }
        }

        static void ImportTmpEssentials()
        {
            string package = FindTmpPackage();
            if (package == null)
            {
                Debug.LogError("[Umbral] TMP Essential Resources package was not found.");
                return;
            }

            AssetDatabase.importPackageCompleted -= OnTmpImported;
            AssetDatabase.importPackageCompleted += OnTmpImported;
            AssetDatabase.ImportPackage(package, false);
        }

        static void OnTmpImported(string packageName)
        {
            if (packageName != TmpPackageName && packageName.IndexOf("TMP", StringComparison.OrdinalIgnoreCase) < 0)
                return;
            AssetDatabase.importPackageCompleted -= OnTmpImported;
            EditorApplication.delayCall += TryRun;
        }

        static string FindTmpPackage()
        {
            string cache = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Library/PackageCache");
            if (!Directory.Exists(cache))
                return null;
            string[] dirs = Directory.GetDirectories(cache, "com.unity.ugui@*");
            for (int i = 0; i < dirs.Length; i++)
            {
                string candidate = Path.Combine(dirs[i], "Package Resources/TMP Essential Resources.unitypackage");
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        static bool HasTmpFont()
        {
            return FindFont() != null;
        }

        static TMP_FontAsset FindFont()
        {
            string[] guids = AssetDatabase.FindAssets("LiberationSans t:TMP_FontAsset");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (font != null)
                    return font;
            }

            return null;
        }

        static void Run()
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S0"));
            CopyReferencedPortraits();
            EnsurePanel();
            AssetDatabase.Refresh();
            ConfigureSprites();
            ConfigureAudio();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EnsureSortingLayers();
            var catalog = BuildCatalog();
            EnsureAtlases();
            ApplyPlayerSettings();
            var font = FindFont();
            if (font == null)
                throw new InvalidOperationException("TMP font is still missing.");
            EnsureScene("Assets/Umbral/Scenes/Bootstrap.unity", () => BuildBootstrap());
            EnsureScene("Assets/Umbral/Scenes/MainMenu.unity", () => BuildMainMenu(font));
            EnsureScene("Assets/Umbral/Scenes/Battle.unity", () => BuildBattle(font, catalog));
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Umbral/Scenes/Bootstrap.unity", true),
                new EditorBuildSettingsScene("Assets/Umbral/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Umbral/Scenes/Battle.unity", true)
            };
            WriteEnvironment();
            AssetDatabase.SaveAssets();
        }

        static void CopyReferencedPortraits()
        {
            string project = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string data = Path.Combine(project, "Assets/Umbral/Resources/Umbral/Data");
            if (!CatalogLoader.TryLoad(new FileContentSource(data), out var document, out string error))
                throw new InvalidOperationException(error);
            string source = Path.Combine(project, "SourceArt/Portraits");
            string dest = Path.Combine(project, "Assets/Umbral/Art/Portraits");
            Directory.CreateDirectory(dest);
            var copied = new HashSet<string>();
            for (int i = 0; i < document.Units.Count; i++)
            {
                string name = document.Units[i].Portrait;
                if (!copied.Add(name))
                    continue;
                string from = Path.Combine(source, name);
                string to = Path.Combine(dest, name);
                if (!File.Exists(from))
                    throw new FileNotFoundException("Portrait source missing.", from);
                if (!File.Exists(to) || new FileInfo(from).Length != new FileInfo(to).Length)
                    File.Copy(from, to, true);
            }
        }

        static void EnsurePanel()
        {
            string absolute = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, PanelPath);
            if (File.Exists(absolute))
                return;
            Directory.CreateDirectory(Path.GetDirectoryName(absolute));
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var pixels = new Color32[256];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(absolute, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        static void ConfigureSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Umbral/Art" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    continue;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;
                Describe(path, out float ppu, out Vector2 pivot, out bool center, out bool fullRect);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                bool changed = importer.textureType != TextureImporterType.Sprite
                    || importer.spriteImportMode != SpriteImportMode.Single
                    || importer.mipmapEnabled
                    || !importer.alphaIsTransparency
                    || importer.wrapMode != TextureWrapMode.Clamp
                    || importer.filterMode != FilterMode.Bilinear
                    || importer.textureCompression != TextureImporterCompression.Uncompressed
                    || Math.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f
                    || settings.spriteMeshType != (fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight)
                    || (center && settings.spriteAlignment != (int)SpriteAlignment.Center)
                    || (!center && (settings.spriteAlignment != (int)SpriteAlignment.Custom || (settings.spritePivot - pivot).sqrMagnitude > 0.0001f));
                if (!changed)
                    continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = ppu;
                settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
                settings.spriteAlignment = center ? (int)SpriteAlignment.Center : (int)SpriteAlignment.Custom;
                settings.spritePivot = center ? new Vector2(0.5f, 0.5f) : pivot;
                settings.spritePixelsPerUnit = ppu;
                settings.alphaIsTransparency = true;
                settings.readable = false;
                importer.SetTextureSettings(settings);
                var platform = importer.GetDefaultPlatformTextureSettings();
                platform.maxTextureSize = 2048;
                platform.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SetPlatformTextureSettings(platform);
                importer.SaveAndReimport();
            }
        }

        static void Describe(string path, out float ppu, out Vector2 pivot, out bool center, out bool fullRect)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            pivot = new Vector2(0.5f, 0.1f);
            if (path.Contains("/Portraits/"))
            {
                ppu = 96f; center = true; fullRect = true; return;
            }
            if (path.Contains("/Units/") || path.Contains("/Enemies/"))
            {
                ppu = 96f; center = false; fullRect = false; return;
            }
            if (path.Contains("/Terrain/"))
            {
                bool prop = Array.IndexOf(PropNames, name) >= 0;
                ppu = prop ? 128f : 64f;
                center = !prop;
                fullRect = !prop;
                return;
            }
            ppu = 64f;
            center = true;
            fullRect = true;
        }

        static void ConfigureAudio()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Umbral/Audio" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                    continue;
                var sample = importer.defaultSampleSettings;
                bool changed = !importer.forceToMono
                    || sample.loadType != AudioClipLoadType.DecompressOnLoad
                    || sample.compressionFormat != AudioCompressionFormat.ADPCM
                    || sample.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate;
                if (!changed)
                    continue;
                importer.forceToMono = true;
                importer.loadInBackground = false;
                sample.loadType = AudioClipLoadType.DecompressOnLoad;
                sample.compressionFormat = AudioCompressionFormat.ADPCM;
                sample.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = sample;
                importer.SaveAndReimport();
            }
        }

        static void EnsureSortingLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                throw new InvalidOperationException("TagManager asset was not found.");
            var tagManager = new SerializedObject(assets[0]);
            var layers = tagManager.FindProperty("m_SortingLayers");
            for (int i = 0; i < SortingLayers.Length; i++)
            {
                if (HasLayer(layers, SortingLayers[i]))
                    continue;
                layers.InsertArrayElementAtIndex(layers.arraySize);
                var layer = layers.GetArrayElementAtIndex(layers.arraySize - 1);
                layer.FindPropertyRelative("name").stringValue = SortingLayers[i];
                layer.FindPropertyRelative("uniqueID").intValue = 1771001 + i;
                var locked = layer.FindPropertyRelative("locked");
                if (locked != null)
                    locked.intValue = 0;
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool HasLayer(SerializedProperty layers, string name)
        {
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name)
                    return true;
            }

            return false;
        }

        static UmbralAssetCatalog BuildCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UmbralAssetCatalog>(CatalogPath);
            if (catalog == null)
            {
                Directory.CreateDirectory(Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Assets/Umbral/Resources/Umbral"));
                catalog = ScriptableObject.CreateInstance<UmbralAssetCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.Units = LoadSprites("Assets/Umbral/Art/Units");
            catalog.Enemies = LoadSprites("Assets/Umbral/Art/Enemies");
            catalog.Terrain = LoadSprites("Assets/Umbral/Art/Terrain");
            catalog.Ui = LoadSprites("Assets/Umbral/Art/UI");
            catalog.Fx = LoadSprites("Assets/Umbral/Art/FX");
            catalog.Portraits = LoadSprites("Assets/Umbral/Art/Portraits");
            catalog.Audio = LoadAudio("Assets/Umbral/Audio");
            catalog.Placeholder = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        static List<SpriteRef> LoadSprites(string folder)
        {
            var list = new List<SpriteRef>();
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folder });
            Array.Sort(guids, (a, b) => string.Compare(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b), StringComparison.Ordinal));
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                    continue;
                list.Add(new SpriteRef { Id = Path.GetFileNameWithoutExtension(path), Sprite = sprite });
            }

            return list;
        }

        static List<AudioRef> LoadAudio(string folder)
        {
            var list = new List<AudioRef>();
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
            Array.Sort(guids, (a, b) => string.Compare(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b), StringComparison.Ordinal));
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                    continue;
                list.Add(new AudioRef { Id = Path.GetFileNameWithoutExtension(path), Clip = clip });
            }

            return list;
        }

        static void EnsureAtlases()
        {
            EnsureAtlas("Assets/Umbral/Art/Terrain/Terrain.spriteatlas", "Assets/Umbral/Art/Terrain");
            EnsureAtlas("Assets/Umbral/Art/Units/Units.spriteatlas", "Assets/Umbral/Art/Units");
            EnsureAtlas("Assets/Umbral/Art/Enemies/Enemies.spriteatlas", "Assets/Umbral/Art/Enemies");
            EnsureAtlas("Assets/Umbral/Art/UI/UI.spriteatlas", "Assets/Umbral/Art/UI");
            EnsureAtlas("Assets/Umbral/Art/FX/FX.spriteatlas", "Assets/Umbral/Art/FX");
        }

        static void EnsureAtlas(string assetPath, string folder)
        {
            if (AssetDatabase.LoadAssetAtPath<SpriteAtlas>(assetPath) != null)
                return;
            var atlas = new SpriteAtlas();
            atlas.SetIncludeInBuild(true);
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings
            {
                enableRotation = false,
                enableTightPacking = false,
                padding = 2,
                blockOffset = 1
            });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Bilinear
            });
            var platform = atlas.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = 2048;
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            atlas.SetPlatformSettings(platform);
            AssetDatabase.CreateAsset(atlas, assetPath);
            var packable = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(folder);
            atlas.Add(new[] { packable });
            EditorUtility.SetDirty(atlas);
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "Bastiones del Umbral";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
        }

        static void EnsureScene(string path, Action build)
        {
            if (File.Exists(Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, path)))
            {
                Debug.Log("[Umbral] Keeping existing scene " + path);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, path)));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            build();
            EditorSceneManager.SaveScene(scene, path);
            File.WriteAllText(HierarchyPath(path), Dump(scene));
        }

        static string HierarchyPath(string scenePath)
        {
            string name = Path.GetFileNameWithoutExtension(scenePath).ToLowerInvariant();
            return Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S0/hierarchy_" + name + ".txt");
        }

        static void BuildBootstrap()
        {
            CreateCamera(new Color(0.08f, 0.09f, 0.08f), fitBattle: false);
            new GameObject("AppBootstrap").AddComponent<AppBootstrap>();
        }

        static void BuildMainMenu(TMP_FontAsset font)
        {
            CreateCamera(new Color(0.07f, 0.08f, 0.07f), fitBattle: false);
            CreateEventSystem();
            var safe = CreateCanvas();
            var panel = CreateUi("MenuPanel", safe);
            var panelRect = Stretch(panel);
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(760f, 0f);
            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 16f;
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = panel.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var title = CreateText("Title", panel.transform, font, 64, FontStyles.Bold);
            title.alignment = TextAlignmentOptions.Center;
            MinSize(title.gameObject, 120f);
            var play = CreateButton("PlayButton", panel.transform, font, out var playLabel);
            var company = CreateButton("CompanyButton", panel.transform, font, out var companyLabel);
            var codex = CreateButton("CodexButton", panel.transform, font, out var codexLabel);
            var settings = CreateButton("SettingsButton", panel.transform, font, out var settingsLabel);
            var status = CreateText("MenuStatus", panel.transform, font, 28, FontStyles.Normal);
            MinSize(status.gameObject, 80f);
            status.alignment = TextAlignmentOptions.Center;

            var menu = panel.AddComponent<MainMenuController>();
            var serialized = new SerializedObject(menu);
            serialized.FindProperty("title").objectReferenceValue = title;
            serialized.FindProperty("playLabel").objectReferenceValue = playLabel;
            serialized.FindProperty("companyLabel").objectReferenceValue = companyLabel;
            serialized.FindProperty("codexLabel").objectReferenceValue = codexLabel;
            serialized.FindProperty("settingsLabel").objectReferenceValue = settingsLabel;
            serialized.FindProperty("status").objectReferenceValue = status;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(play.onClick, menu.Play);
            UnityEventTools.AddPersistentListener(company.onClick, menu.ShowPending);
            UnityEventTools.AddPersistentListener(codex.onClick, menu.ShowPending);
            UnityEventTools.AddPersistentListener(settings.onClick, menu.ShowPending);
        }

        static void BuildBattle(TMP_FontAsset font, UmbralAssetCatalog catalog)
        {
            var camera = CreateCamera(new Color(0.05f, 0.07f, 0.06f), fitBattle: true);
            CreateEventSystem();
            var mapObject = new GameObject("Map");
            var map = mapObject.AddComponent<BattleMapView>();
            var safe = CreateCanvas();
            var top = CreateBar("TopBar", safe, true);
            var title = CreateText("BattleTitle", top, font, 40, FontStyles.Bold);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(24f, 0f);
            titleRect.offsetMax = new Vector2(-360f, 0f);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            var back = CreateButton("BackButton", top, font, out var backLabel);
            var backRect = back.GetComponent<RectTransform>();
            backRect.anchorMin = new Vector2(1f, 0.5f);
            backRect.anchorMax = new Vector2(1f, 0.5f);
            backRect.pivot = new Vector2(1f, 0.5f);
            backRect.sizeDelta = new Vector2(320f, 112f);
            backRect.anchoredPosition = new Vector2(-16f, 0f);
            var bottom = CreateBar("BottomBar", safe, false);
            var status = CreateText("BattleStatus", bottom, font, 28, FontStyles.Normal);
            Stretch(status.gameObject).offsetMin = new Vector2(24f, 8f);
            Stretch(status.gameObject).offsetMax = new Vector2(-24f, -8f);
            status.alignment = TextAlignmentOptions.Center;

            var shellObject = new GameObject("BattleShell");
            var shell = shellObject.AddComponent<BattleShellController>();
            var serialized = new SerializedObject(shell);
            serialized.FindProperty("title").objectReferenceValue = title;
            serialized.FindProperty("status").objectReferenceValue = status;
            serialized.FindProperty("backLabel").objectReferenceValue = backLabel;
            serialized.FindProperty("map").objectReferenceValue = map;
            serialized.FindProperty("cameraFit").objectReferenceValue = camera.GetComponent<BattleCameraFit>();
            serialized.FindProperty("assets").objectReferenceValue = catalog;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(back.onClick, shell.BackToMenu);
        }

        static Camera CreateCamera(Color background, bool fitBattle)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = fitBattle ? 6f : 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.transform.position = fitBattle ? new Vector3(10f, 6f, -10f) : new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();
            go.AddComponent<UniversalAdditionalCameraData>();
            if (fitBattle)
                go.AddComponent<BattleCameraFit>();
            return camera;
        }

        static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.actionsAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        }

        static Transform CreateCanvas()
        {
            var go = new GameObject("Canvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var safe = CreateUi("SafeArea", go.transform);
            Stretch(safe);
            safe.AddComponent<SafeAreaFitter>();
            return safe.transform;
        }

        static Transform CreateBar(string name, Transform parent, bool top)
        {
            var go = CreateUi(name, parent);
            var rect = Stretch(go);
            if (top)
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(0f, 128f);
                rect.anchoredPosition = Vector2.zero;
            }
            else
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.sizeDelta = new Vector2(0f, 140f);
                rect.anchoredPosition = Vector2.zero;
            }

            var image = go.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath);
            image.color = new Color(0.08f, 0.07f, 0.06f, 0.82f);
            image.raycastTarget = false;
            return go.transform;
        }

        static Button CreateButton(string name, Transform parent, TMP_FontAsset font, out TMP_Text label)
        {
            var go = CreateUi(name, parent);
            MinSize(go, 112f);
            var image = go.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath);
            image.color = new Color(0.18f, 0.15f, 0.12f, 1f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = image.color;
            colors.highlightedColor = new Color(0.28f, 0.22f, 0.16f, 1f);
            colors.pressedColor = new Color(0.42f, 0.32f, 0.18f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            label = CreateText("Label", go.transform, font, 32, FontStyles.Bold);
            Stretch(label.gameObject);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return button;
        }

        static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style)
        {
            var go = CreateUi(name, parent);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = new Color(0.91f, 0.84f, 0.68f, 1f);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        static GameObject CreateUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        static RectTransform Stretch(GameObject go)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        static void MinSize(GameObject go, float height)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;
            element.minWidth = 280f;
        }

        static string Dump(Scene scene)
        {
            var builder = new StringBuilder();
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                Dump(roots[i].transform, builder, 0);
            return builder.ToString();
        }

        static void Dump(Transform transform, StringBuilder builder, int depth)
        {
            builder.Append(' ', depth * 2);
            builder.AppendLine(transform.name);
            for (int i = 0; i < transform.childCount; i++)
                Dump(transform.GetChild(i), builder, depth + 1);
        }

        static void WriteEnvironment()
        {
            var builder = new StringBuilder();
            builder.AppendLine("unity=" + UnityEngine.Application.unityVersion);
            builder.AppendLine("product=" + PlayerSettings.productName);
            builder.AppendLine("colorSpace=" + PlayerSettings.colorSpace);
            builder.AppendLine("pipeline=URP 2D (template UniversalRP, not migrated)");
            builder.AppendLine("orientation=" + PlayerSettings.defaultInterfaceOrientation);
            builder.AppendLine("runInBackground=" + PlayerSettings.runInBackground);
            string engines = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines");
            if (Directory.Exists(engines))
            {
                string[] dirs = Directory.GetDirectories(engines);
                for (int i = 0; i < dirs.Length; i++)
                    builder.AppendLine("module=" + Path.GetFileName(dirs[i]));
            }

            builder.AppendLine("androidModule=" + Directory.Exists(Path.Combine(engines, "AndroidPlayer")));
            builder.AppendLine("iosModule=" + Directory.Exists(Path.Combine(engines, "iOSSupport")));
            string path = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S0/environment.txt");
            File.WriteAllText(path, builder.ToString());
        }
    }
}
