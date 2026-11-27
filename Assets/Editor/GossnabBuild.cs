using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.UIElements;

namespace Gossnab.EditorTools
{
    public static class GossnabBuild
    {
        [MenuItem("Gossnab/Ensure Runtime Assets")]
        public static void EnsureRuntimeMaterial()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory("Assets/Resources");
            const string path = "Assets/Resources/GossnabBase.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("Gossnab: URP Lit shader was not found.");
                return;
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                material.name = "GossnabBase";
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.white);
            material.SetFloat("_Smoothness", 0.3f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            const string panelPath = "Assets/Resources/GossnabPanelSettings.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.name = "GossnabPanelSettings";
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1536, 864);
                panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panel.match = 0.5f;
                panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Resources/GossnabTheme.tss");
                AssetDatabase.CreateAsset(panel, panelPath);
            }
            panel.referenceResolution = new Vector2Int(1536, 864);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            EditorUtility.SetDirty(panel);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EnsureAudioLibrary();
        }

        private static void EnsureAudioLibrary()
        {
            string[] newTracks =
            {
                "Assets/Music/stargame_groove_1.mp3", "Assets/Music/stargame_groove_2.mp3",
                "Assets/Music/stargame_groove_3.mp3", "Assets/Music/stargame_groove_4.mp3",
                "Assets/Music/general_groove_1.mp3", "Assets/Music/general_groove_2.mp3",
                "Assets/Music/general_groove_3.mp3", "Assets/Music/general_groove_4.mp3",
                "Assets/Music/general_groove_5.mp3", "Assets/Music/general_groove_6.mp3",
                "Assets/Music/end_game_groove_1.mp3", "Assets/Music/end_game_groove_2.mp3",
                "Assets/Music/end_game_groove_3.mp3", "Assets/Music/end_game_groove_4.mp3",
                "Assets/Music/end_game_groove_5.mp3"
            };
            for (int i = 0; i < newTracks.Length; i++)
            {
                AssetDatabase.ImportAsset(newTracks[i], ImportAssetOptions.ForceUpdate);
            }

            const string assetPath = "Assets/Resources/GossnabAudioLibrary.asset";
            var library = AssetDatabase.LoadAssetAtPath<GossnabAudioLibrary>(assetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<GossnabAudioLibrary>();
                AssetDatabase.CreateAsset(library, assetPath);
            }

            library.mainMenu = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/main_menu.mp3");
            library.startGameMusic = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/stargame_groove_1.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/stargame_groove_2.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/stargame_groove_3.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/stargame_groove_4.mp3")
            };
            library.gameplayMusic = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/general_groove_1.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/general_groove_2.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/general_groove_3.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/general_groove_4.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/general_groove_5.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/general_groove_6.mp3")
            };
            library.win = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/player_won.mp3");
            library.lose = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/player_lost.mp3");
            library.endGameMusic = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/end_game_groove_1.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/end_game_groove_2.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/end_game_groove_3.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/end_game_groove_4.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/end_game_groove_5.mp3")
            };
            library.footsteps = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/footstep_1.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/footstep_2.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/footstep_3.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/footstep_4.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/footstep_5.wav")
            };
            library.uiClicks = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/ui_click_1.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/ui_click_2.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/ui_click_3.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/ui_click_4.wav")
            };
            library.delivered = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/package_delivered.wav");
            library.penalty = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/penalty_added.wav");
            library.packageHitLow = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/package_hit_low.wav");
            library.packageHitMedium = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/package_hit_medium.wav");
            library.packageHitHard = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/package_hit_hard.wav");
            library.glassBreak = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/package_hit_glass_break.wav");
            library.shopOpen = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/shop_open.mp3");
            library.shopBuy = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/shop_buy.mp3");
            AssetDatabase.ImportAsset("Assets/Sounds/scan.mp3", ImportAssetOptions.ForceUpdate);
            library.scan = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/scan.mp3");
            library.alert = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/ui_alert_sound.wav");
            library.newPackage = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/new_package.wav");
            library.newPremiumPackage = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/new_premium_package.wav");
            AssetDatabase.ImportAsset("Assets/Sounds/new_pvz_package.wav", ImportAssetOptions.ForceUpdate);
            library.newPvzPackage = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/new_pvz_package.wav");
            library.sleepSounds = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/coworker_sleep_1.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/coworker_sleep_2.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/coworker_sleep_3.wav")
            };

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Gossnab/Build Windows Test")]
        public static void BuildWindowsTest()
        {
            EnsureRuntimeMaterial();
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = "Build/Gossnab.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("GOSSBUILD: " + report.summary.result + " errors=" + report.summary.totalErrors +
                      " size=" + report.summary.totalSize);
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
