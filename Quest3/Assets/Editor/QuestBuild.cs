using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using Nemesis.Boxing;

public static class QuestBuild
{
    const BuildTargetGroup Group = BuildTargetGroup.Android;
    const string Arena = "Assets/Scenes/Phase6_NemesisArena.unity";
    const string Loader = "UnityEngine.XR.OpenXR.OpenXRLoader";
    public const string Identifier = "com.nemesis.boxing.quest";
    static readonly string[] Profiles = {
        "com.unity.openxr.feature.metaquest",
        "com.unity.openxr.feature.input.oculustouch",
        "com.unity.openxr.feature.input.metaquestplus"
    };

    [MenuItem("Nemesis/Quest/Configure Android")]
    public static void Configure()
    {
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget all))
        {
            all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(all, "Assets/QuestXRSettings.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, all, true);
        }
        if (!all.HasSettingsForBuildTarget(Group)) all.CreateDefaultSettingsForBuildTarget(Group);
        if (!all.HasManagerSettingsForBuildTarget(Group)) all.CreateDefaultManagerSettingsForBuildTarget(Group);
        var general = all.SettingsForBuildTarget(Group);
        general.InitManagerOnStart = true;
        var manager = all.ManagerSettingsForBuildTarget(Group);
        if (!manager.activeLoaders.Any(x=>x is OpenXRLoader) &&
            !XRPackageMetadataStore.AssignLoader(manager, Loader, Group))
            throw new Exception("Could not assign Android OpenXR loader");
        FeatureHelpers.RefreshFeatures(Group);
        foreach (var id in Profiles)
        {
            var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(Group,id);
            if (!feature) throw new Exception("Missing OpenXR feature " + id);
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }
        var xr = OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
        xr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
        xr.latencyOptimization = OpenXRSettings.LatencyOptimization.PrioritizeInputPolling;
        EditorUtility.SetDirty(xr);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(all);
        PlayerSettings.productName = "Nemesis Boxing VR";
        PlayerSettings.companyName = "Nemesis";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,Identifier);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});
        EditorUserBuildSettings.buildAppBundle = false;
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(Arena,true)};
        AssetDatabase.SaveAssets();
        Validate();
    }

    [MenuItem("Nemesis/Quest/Validate")]
    public static void Validate()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android ||
            PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != Identifier ||
            !File.Exists(Arena))
            throw new Exception("Select Android and run QuestBuild.Configure in the Quest checkout.");
        var general = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(Group);
        if (!general || !general.InitManagerOnStart || !general.Manager.activeLoaders.Any(x=>x is OpenXRLoader))
            throw new Exception("XR startup disabled");
        foreach (var id in Profiles)
            if (!FeatureHelpers.GetFeatureWithIdForBuildTarget(Group,id).enabled)
                throw new Exception("Disabled profile " + id);
        var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
        if (settings.renderMode != OpenXRSettings.RenderMode.SinglePassInstanced ||
            settings.latencyOptimization != OpenXRSettings.LatencyOptimization.PrioritizeInputPolling ||
            PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64 ||
            PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP ||
            PlayerSettings.GetGraphicsAPIs(BuildTarget.Android).First() != GraphicsDeviceType.Vulkan)
            throw new Exception("Quest target must use ARM64 IL2CPP Vulkan");
        var punch = new QuestRing.Extension();
        if (punch.Sample(.45f,.01f) || punch.Sample(.25f,.01f) || !punch.Sample(.41f,.02f) ||
            punch.Sample(.52f,.02f) || punch.Sample(.22f,.02f) || !punch.Sample(.43f,.02f) ||
            QuestRing.StrikeName(-1,Vector2.zero)!="A_JAB" || QuestRing.StrikeName(1,Vector2.zero)!="A_CRS" ||
            QuestRing.StrikeName(1,Vector2.up)!="A_UPP" || QuestRing.StrikeName(-1,Vector2.left)!="A_HKL")
            throw new Exception("Quest input regression");
        Debug.Log("QUEST VALIDATION PASS - Android loader, profiles, graphics, strikes");
    }

    [MenuItem("Nemesis/Quest/Build APK")]
    public static void Build()
    {
        Validate();
        Directory.CreateDirectory("Builds/Quest");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[]{ Arena }, target = BuildTarget.Android,
            locationPathName = "Builds/Quest/Nemesis-Quest3.apk"
        });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Quest APK failed");
        Debug.Log("QUEST APK PASS " + report.summary.totalSize);
    }
}
