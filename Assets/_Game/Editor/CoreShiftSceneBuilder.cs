using System;
using System.Collections.Generic;
using System.IO;
using CoreShift;
using Unity.Cinemachine;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CoreShift.Editor
{
    public static class CoreShiftSceneBuilder
    {
        private const string MainScenePath = "Assets/_Game/Scenes/Main.unity";
        private const string BalanceAssetPath = "Assets/_Game/Data/CoreShiftBalance.asset";
        private const string DisplayFontAssetPath = "Assets/BlackMassSoftware/FloatingTextEngineLite/Runtime/Fonts/Oswald-VariableFont_wght SDF.asset";
        private const string UiBurstSpritePath = "Assets/Plugins/AllIn1Assets/AllIn1SpriteShader/Demo/Textures/splotch.png";
        private const string UiBurstMaterialPath = "Assets/Plugins/AllIn1Assets/AllIn1SpriteShader/Materials/UIStencil.mat";
        private const string NeonLineMaterialPath = "Assets/_Game/Materials/CORE SHIFT Neon Line.mat";
        private const string ScreenOverlayMaterialPath = "Assets/_Game/Materials/CORE SHIFT Screen Overlay.mat";
        private const string SpriteMaterialPath = "Assets/_Game/Materials/CORE SHIFT Sprite Emissive.mat";
        private const string LightSpritePath = "Assets/_Game/Resources/CORE_SHIFT_Art/CORE SHIFT Light Interceptor v2.png";
        private const string HeavySpritePath = "Assets/_Game/Resources/CORE_SHIFT_Art/CORE SHIFT Heavy Tank v2.png";
        private const string ArenaSpritePath = "Assets/_Game/Art/Generated/CORE SHIFT Arena Floor.png";
        private const float GeneratedSpritePixelsPerUnit = 700f;
        private const string VolumeProfilePath = "Assets/Settings/GlobalVolumeProfile.asset";

        [MenuItem("CORE SHIFT/Create Main Scene")]
        public static void CreateMainScene()
        {
            EnsureFolders();
            CoreShiftBalance balance = LoadOrCreateBalance();
            Material neonLineMaterial = EnsureMaterialAsset(NeonLineMaterialPath, "CORE SHIFT/Cyberpunk/Neon Line");
            Material screenOverlayMaterial = EnsureMaterialAsset(ScreenOverlayMaterialPath, "CORE SHIFT/Cyberpunk/Screen Overlay");
            Material spriteMaterial = EnsureMaterialAsset(SpriteMaterialPath, "CORE SHIFT/Cyberpunk/Sprite Emissive");
            Sprite lightSprite = EnsureSpriteAsset(LightSpritePath, true);
            Sprite heavySprite = EnsureSpriteAsset(HeavySpritePath, true);
            Sprite arenaSprite = EnsureSpriteAsset(ArenaSpritePath, false);
            VolumeProfile volumeProfile = ConfigurePostProcessingProfile();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = balance.cameraHeight * 0.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(11f / 255f, 16f / 255f, 32f / 255f, 1f);
            UniversalAdditionalCameraData cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            CinemachineBrain cameraBrain = cameraObject.AddComponent<CinemachineBrain>();
            cameraBrain.IgnoreTimeScale = true;
            CinemachineExternalImpulseListener impulseListener = cameraObject.AddComponent<CinemachineExternalImpulseListener>();
            impulseListener.Gain = 1.15f;
            impulseListener.Use2DDistance = true;
            CinemachineImpulseSource impulseSource = cameraObject.AddComponent<CinemachineImpulseSource>();

            GameObject cinematicCameraObject = new GameObject("CORE SHIFT | Cinemachine Main Camera");
            CinemachineCamera cinematicCamera = cinematicCameraObject.AddComponent<CinemachineCamera>();
            GameObject cinematicTargetObject = new GameObject("CORE SHIFT | Cinemachine Tracking Target");
            CinemachineFollow cinematicFollow = cinematicCameraObject.AddComponent<CinemachineFollow>();
            cinematicFollow.FollowOffset = new Vector3(0f, 0f, -10f);
            cinematicFollow.TrackerSettings.PositionDamping = new Vector3(0.32f, 0.32f, 0f);
            cinematicCamera.Follow = cinematicTargetObject.transform;
            LensSettings cameraLens = cinematicCamera.Lens;
            cameraLens.OrthographicSize = camera.orthographicSize;
            cinematicCamera.Lens = cameraLens;

            ViewportFitter fitter = cameraObject.AddComponent<ViewportFitter>();
            fitter.Configure(camera, balance.arenaWidth + 2f, balance.arenaHeight + 2f);
            cameraObject.AddComponent<AudioListener>();

            GameObject volumeObject = new GameObject("CORE SHIFT Global Volume");
            Volume postProcessingVolume = volumeObject.AddComponent<Volume>();
            postProcessingVolume.isGlobal = true;
            postProcessingVolume.weight = 1f;
            postProcessingVolume.sharedProfile = volumeProfile;
            cameraData.volumeLayerMask = 1 << volumeObject.layer;

            GameObject gameObject = new GameObject("CORE SHIFT Game");
            CoreShiftGame game = gameObject.AddComponent<CoreShiftGame>();
            game.Configure(balance, camera, fitter);
            game.ConfigureCinemachine(cinematicCamera, cinematicTargetObject.transform, impulseSource);
            game.ConfigureUiAssets(
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DisplayFontAssetPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(UiBurstSpritePath),
                AssetDatabase.LoadAssetAtPath<Material>(UiBurstMaterialPath));
            game.ConfigureCyberpunkAssets(neonLineMaterial, screenOverlayMaterial, postProcessingVolume);
            game.ConfigureGeneratedArt(lightSprite, heavySprite, arenaSprite, spriteMaterial);

            EditorSceneManager.SaveScene(scene, MainScenePath);
            SetStartupScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("CORE SHIFT Main scene created at " + MainScenePath + ". The template SampleScene was kept on disk.");
        }

        [MenuItem("CORE SHIFT/Build WebGL")]
        public static void BuildWebGL()
        {
            if (!File.Exists(MainScenePath))
                throw new FileNotFoundException("Create the CORE SHIFT Main scene before building.", MainScenePath);

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputPath = Path.Combine(projectRoot, "Build", "WebGL-Contest");
            Directory.CreateDirectory(outputPath);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("CORE SHIFT WebGL build failed with result " + report.summary.result + ". See the Unity build log for details.");

            Debug.Log("CORE SHIFT WebGL build succeeded: " + outputPath);
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory("Assets/_Game/Scenes");
            Directory.CreateDirectory("Assets/_Game/Data");
            Directory.CreateDirectory("Assets/_Game/Editor");
            Directory.CreateDirectory("Assets/_Game/Materials");
            Directory.CreateDirectory("Assets/_Game/Scripts");
            Directory.CreateDirectory("Assets/_Game/Shaders");
            Directory.CreateDirectory("Assets/_Game/Art/Generated");
        }

        private static Sprite EnsureSpriteAsset(string path, bool transparent)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Generated CORE SHIFT art is missing.", path);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Could not configure generated sprite at " + path);

            bool changed = importer.textureType != TextureImporterType.Sprite ||
                           importer.spriteImportMode != SpriteImportMode.Single ||
                           importer.alphaIsTransparency != transparent ||
                           importer.mipmapEnabled ||
                           importer.filterMode != FilterMode.Bilinear ||
                           importer.spritePixelsPerUnit != GeneratedSpritePixelsPerUnit;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = transparent;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.spritePixelsPerUnit = GeneratedSpritePixelsPerUnit;
            importer.textureCompression = TextureImporterCompression.Compressed;
            if (changed)
                importer.SaveAndReimport();

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                throw new InvalidOperationException("Generated art did not import as a Sprite: " + path);
            return sprite;
        }

        private static Material EnsureMaterialAsset(string path, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
                throw new InvalidOperationException("Could not find shader '" + shaderName + "'. Wait for shader import and retry.");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            if (shaderName == "CORE SHIFT/Cyberpunk/Neon Line")
            {
                material.color = Color.white;
                material.SetFloat("_EmissionStrength", 1.5f);
                material.SetFloat("_PulseSpeed", 1.2f);
                material.SetFloat("_PulseAmount", 0.06f);
            }
            else if (shaderName == "CORE SHIFT/Cyberpunk/Screen Overlay")
            {
                material.SetColor("_Tint", new Color(0.55f, 0.88f, 1f, 1f));
                material.SetFloat("_ScanlineDensity", 280f);
                material.SetFloat("_ScanlineStrength", 0.024f);
                material.SetFloat("_SweepStrength", 0.038f);
                material.SetFloat("_SweepWidth", 0.024f);
                material.SetFloat("_SweepSpeed", 0.12f);
                material.SetFloat("_GlitchStrength", 0.004f);
                material.SetFloat("_ImpactPulse", 0f);
                material.SetColor("_ImpactColor", new Color(0.12f, 0.92f, 1f, 1f));
            }
            else if (shaderName == "CORE SHIFT/Cyberpunk/Sprite Emissive")
            {
                material.SetColor("_Color", Color.white);
                material.SetColor("_GlowColor", new Color(0.15f, 0.88f, 1f, 1f));
                material.SetFloat("_EmissionStrength", 1.25f);
                material.SetFloat("_PulseSpeed", 2.4f);
                material.SetFloat("_PulseAmount", 0.1f);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static VolumeProfile ConfigurePostProcessingProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = AssetDatabase.LoadMainAssetAtPath(VolumeProfilePath) as VolumeProfile;
            }

            if (profile == null)
            {
                const string fallbackPath = "Assets/_Game/Data/CORE SHIFT Cyberpunk Volume Profile.asset";
                profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(fallbackPath);
                if (profile == null)
                {
                    profile = ScriptableObject.CreateInstance<VolumeProfile>();
                    profile.name = "CORE SHIFT Cyberpunk Volume Profile";
                    AssetDatabase.CreateAsset(profile, fallbackPath);
                }
            }

            Bloom bloom = GetOrAdd<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.78f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 1.2f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.68f;
            bloom.tint.overrideState = true;
            bloom.tint.value = new Color(0.64f, 0.88f, 1f, 1f);

            Vignette vignette = GetOrAdd<Vignette>(profile);
            vignette.active = true;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.035f, 0.055f, 0.12f, 1f);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.2f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.68f;

            ChromaticAberration chromatic = GetOrAdd<ChromaticAberration>(profile);
            chromatic.active = true;
            chromatic.intensity.overrideState = true;
            chromatic.intensity.value = 0.042f;

            FilmGrain filmGrain = GetOrAdd<FilmGrain>(profile);
            filmGrain.active = true;
            filmGrain.intensity.overrideState = true;
            filmGrain.intensity.value = 0.18f;
            filmGrain.response.overrideState = true;
            filmGrain.response.value = 0.82f;

            Tonemapping tonemapping = GetOrAdd<Tonemapping>(profile);
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            ColorAdjustments colorGrade = GetOrAdd<ColorAdjustments>(profile);
            colorGrade.active = true;
            colorGrade.postExposure.overrideState = true;
            colorGrade.postExposure.value = 0.08f;
            colorGrade.contrast.overrideState = true;
            colorGrade.contrast.value = 18f;
            colorGrade.saturation.overrideState = true;
            colorGrade.saturation.value = 8f;
            colorGrade.colorFilter.overrideState = true;
            colorGrade.colorFilter.value = new Color(0.88f, 0.96f, 1f, 1f);

            WhiteBalance whiteBalance = GetOrAdd<WhiteBalance>(profile);
            whiteBalance.active = true;
            whiteBalance.temperature.overrideState = true;
            whiteBalance.temperature.value = -6f;
            whiteBalance.tint.overrideState = true;
            whiteBalance.tint.value = 5f;

            LensDistortion lensDistortion = GetOrAdd<LensDistortion>(profile);
            lensDistortion.active = true;
            lensDistortion.intensity.overrideState = true;
            lensDistortion.intensity.value = -0.07f;
            lensDistortion.scale.overrideState = true;
            lensDistortion.scale.value = 1f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component))
                return component;
            return profile.Add<T>(true);
        }

        private static CoreShiftBalance LoadOrCreateBalance()
        {
            CoreShiftBalance balance = AssetDatabase.LoadAssetAtPath<CoreShiftBalance>(BalanceAssetPath);
            if (balance != null)
                return balance;

            balance = ScriptableObject.CreateInstance<CoreShiftBalance>();
            AssetDatabase.CreateAsset(balance, BalanceAssetPath);
            return balance;
        }

        private static void SetStartupScene()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            EditorBuildSettingsScene[] currentScenes = EditorBuildSettings.scenes;

            for (int i = 0; i < currentScenes.Length; i++)
            {
                EditorBuildSettingsScene existing = currentScenes[i];
                if (existing.path == MainScenePath)
                    continue;

                if (existing.path == "Assets/Scenes/SampleScene.unity")
                    scenes.Add(new EditorBuildSettingsScene(existing.path, false));
                else
                    scenes.Add(existing);
            }

            scenes.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
