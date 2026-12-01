using System;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace CoreShift.Editor
{
    public static class CoreShiftBuildProfileSetup
    {
        private const string ProfileName = "CORE SHIFT - Web Build";
        private const string MainScenePath = "Assets/_Game/Scenes/Main.unity";
        private static bool profileCreationPending;

        [InitializeOnLoadMethod]
        private static void QueueProfileSetup()
        {
            EditorApplication.delayCall += CreateProfileIfMissing;
        }

        [MenuItem("CORE SHIFT/Setup Web Build Profile")]
        public static void SetupWebBuildProfile()
        {
            if (profileCreationPending)
                return;

            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath))
            {
                Debug.LogError("Create the CORE SHIFT Main scene before setting up the Web build profile.");
                return;
            }

            BuildProfile profile = FindProfile();
            if (profile != null)
            {
                ConfigureProfile(profile);
                return;
            }

            if (!TryFindInstalledWebPlatform(out InstalledPlatformInfo webPlatform))
            {
                Debug.LogError("The Unity Web platform module is not installed. Install WebGL Build Support, then run CORE SHIFT/Setup Web Build Profile again.");
                return;
            }

            profileCreationPending = true;
            BuildProfile.CreateBuildProfile(webPlatform.platformGuid, ProfileName, ConfigureProfile);
        }

        private static void CreateProfileIfMissing()
        {
            if (FindProfile() != null ||
                !AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) ||
                !TryFindInstalledWebPlatform(out InstalledPlatformInfo webPlatform))
                return;

            profileCreationPending = true;
            BuildProfile.CreateBuildProfile(webPlatform.platformGuid, ProfileName, ConfigureProfile);
        }

        private static BuildProfile FindProfile()
        {
            string[] profileGuids = AssetDatabase.FindAssets("t:BuildProfile");
            for (int i = 0; i < profileGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(profileGuids[i]);
                BuildProfile profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
                if (profile != null && profile.name == ProfileName)
                    return profile;
            }

            return null;
        }

        private static bool TryFindInstalledWebPlatform(out InstalledPlatformInfo webPlatform)
        {
            var platforms = BuildProfile.GetInstalledPlatformModules();
            for (int i = 0; i < platforms.Count; i++)
            {
                string name = platforms[i].displayName;
                if (string.Equals(name, "Web", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "WebGL", StringComparison.OrdinalIgnoreCase))
                {
                    webPlatform = platforms[i];
                    return true;
                }
            }

            webPlatform = default;
            return false;
        }

        private static void ConfigureProfile(BuildProfile profile)
        {
            profileCreationPending = false;
            if (profile == null)
                return;

            profile.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            profile.overrideGlobalScenes = true;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            BuildProfile.SetActiveBuildProfile(profile);
            Debug.Log("CORE SHIFT Web build profile is active and includes only the Main scene. No player build was started.");
        }
    }
}
