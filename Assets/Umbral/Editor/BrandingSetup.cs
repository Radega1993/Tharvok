using System;
using System.IO;
using Umbral.Presentation.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace Umbral.EditorTools
{
    public static class BrandingSetup
    {
        const string IconDir = "Assets/Tharvok/Art/Branding/V1_1/";
        const string VideoPath = "Assets/Tharvok/Video/THARVOK_Intro_1080p.mp4";
        const string FallbackPath = "Assets/Tharvok/Art/Branding/V1_1/THARVOK_Intro_Fallback.jpg";
        const string BootstrapPath = "Assets/Umbral/Scenes/Bootstrap.unity";

        static readonly int[] KnownSizes = { 16, 32, 48, 64, 72, 96, 128, 144, 180, 192, 256, 512, 1024 };

        [MenuItem("Umbral/Branding/Apply")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop play mode before applying branding.");

            KeepNativeSplash();
            PlayerSettings.productName = "THARVOK";
            AssetDatabase.ImportAsset("Assets/Tharvok/Art/Branding/V1_1", ImportAssetOptions.ImportRecursive);
            CopyDesktopMovie();
            AssignIcons(BuildTargetGroup.Standalone);
            AssignIcons(BuildTargetGroup.Unknown);
            if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                AssignIcons(BuildTargetGroup.Android);
            else
                Debug.Log("[THARVOK] Android icons NOT RUN. The Android module is not installed.");
            if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
                AssignIcons(BuildTargetGroup.iOS);
            else
                Debug.Log("[THARVOK] iOS icons NOT RUN. The iOS module is not installed.");

            UmbralArtCatalog.BindBranding();
            WireIntro();
            AssetDatabase.SaveAssets();
            Debug.Log("[THARVOK] Branding applied. product=" + PlayerSettings.productName
                + " splash=" + PlayerSettings.SplashScreen.show
                + " unityLogo=" + PlayerSettings.SplashScreen.showUnityLogo);
        }

        static void KeepNativeSplash()
        {
            if (!PlayerSettings.SplashScreen.show || !PlayerSettings.SplashScreen.showUnityLogo)
                Debug.LogWarning("[THARVOK] The native Unity splash is not fully enabled. It was left unchanged.");
        }

        static void CopyDesktopMovie()
        {
            const string folder = "Assets/StreamingAssets";
            Directory.CreateDirectory(folder);
            const string webm = "Assets/Tharvok/Video/THARVOK_Intro_1080p.webm";
            string destination = Path.Combine(folder, "THARVOK_Intro_1080p.webm");
            if (File.Exists(webm))
                File.Copy(webm, destination, true);
            AssetDatabase.DeleteAsset(Path.Combine(folder, "THARVOK_Intro_1080p.mp4"));
            AssetDatabase.ImportAsset(destination);
        }

        static void AssignIcons(BuildTargetGroup group)
        {
            int[] sizes = PlayerSettings.GetIconSizesForTargetGroup(group);
            if (sizes == null || sizes.Length == 0)
            {
                Debug.Log("[THARVOK] icons " + group + " NOT RUN (no sizes).");
                return;
            }

            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < sizes.Length; i++)
                icons[i] = Icon(sizes[i]);
            PlayerSettings.SetIconsForTargetGroup(group, icons);
            Debug.Log("[THARVOK] icons " + group + " sizes=" + string.Join(",", sizes));
        }

        static Texture2D Icon(int size)
        {
            Texture2D exact = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "THARVOK_Icon_" + size + ".png");
            if (exact != null)
                return exact;
            int best = KnownSizes[0];
            int delta = int.MaxValue;
            for (int i = 0; i < KnownSizes.Length; i++)
            {
                int gap = Math.Abs(KnownSizes[i] - size);
                if (gap < delta)
                {
                    delta = gap;
                    best = KnownSizes[i];
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "THARVOK_Icon_" + best + ".png");
        }

        static void WireIntro()
        {
            VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoPath);
            Sprite still = AssetDatabase.LoadAssetAtPath<Sprite>(FallbackPath);
            if (still == null)
                throw new InvalidOperationException("Missing intro fallback at " + FallbackPath);
            if (clip == null)
                Debug.LogWarning("[THARVOK] The Linux editor cannot import this H.264 file. The player reads Assets/StreamingAssets/THARVOK_Intro_1080p.webm.");

            Scene previous = SceneManager.GetActiveScene();
            string previousPath = previous.path;
            var scene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
            AppBootstrap bootstrap = UnityEngine.Object.FindAnyObjectByType<AppBootstrap>();
            if (bootstrap == null)
                throw new InvalidOperationException("Bootstrap scene has no AppBootstrap.");
            BrandIntro intro = bootstrap.GetComponent<BrandIntro>();
            if (intro == null)
                intro = bootstrap.gameObject.AddComponent<BrandIntro>();
            var serialized = new SerializedObject(intro);
            serialized.FindProperty("clip").objectReferenceValue = clip;
            serialized.FindProperty("fallback").objectReferenceValue = still;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!string.IsNullOrEmpty(previousPath)
                && previousPath != BootstrapPath
                && File.Exists(previousPath))
                EditorSceneManager.OpenScene(previousPath, OpenSceneMode.Single);
        }
    }
}
