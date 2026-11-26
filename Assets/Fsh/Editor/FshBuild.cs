// Fsh - one-click / CI build. Sets every Quest 3 setting, makes the scene, builds build/Fsh.apk.
// In Unity: menu Fsh > Build APK.   In GitHub Actions: buildMethod Fsh.EditorTools.FshBuild.BuildApk
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;

namespace Fsh.EditorTools
{
    public static class FshBuild
    {
        const string ScenePath = "Assets/Fsh/Fsh.unity";

        [MenuItem("Fsh/Build APK")]
        public static void BuildApk()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            PlayerSettings.companyName = "Roseisonvr";
            PlayerSettings.productName = "Fsh";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.roseisonvr.fsh");
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.forceInternetPermission = true; // needed to reach the headset's debug port
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;

            EnableOculusXR();
            MakeScene();
            TryMetaManifest();

            Directory.CreateDirectory("build");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "build/Fsh.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log(ok ? "[Fsh] Built build/Fsh.apk" : "[Fsh] Build failed: " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static void EnableOculusXR()
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            if (!perTarget)
            {
                Directory.CreateDirectory("Assets/XR");
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettings.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }
            if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Android)) perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android)) perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            var general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            general.InitManagerOnStart = true;
            XRPackageMetadataStore.AssignLoader(general.AssignedSettings, "Unity.XR.Oculus.OculusLoader", BuildTargetGroup.Android);
            AssetDatabase.SaveAssets();
        }

        static void MakeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = new GameObject("OVRCameraRig");
            rig.AddComponent<OVRCameraRig>();
            rig.AddComponent<OVRManager>();
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(50, -30, 0);
            Directory.CreateDirectory("Assets/Fsh");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // Meta's store-ready AndroidManifest (VR intent, Quest 3 support). Called by reflection
        // because the method name has moved between Meta SDK versions.
        static void TryMetaManifest()
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType("OVRManifestPreprocessor");
                var m = t?.GetMethod("GenerateManifestForSubmission",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (m != null) { try { m.Invoke(null, null); } catch { } return; }
            }
        }
    }
}
