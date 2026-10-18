using System;
using System.IO;
using System.Linq;
using DollShop.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.Editor
{
    public static class W3ProjectTools
    {
        [MenuItem("Doll Shop/W3/Open Playable Shop")]
        [MenuItem("Doll Shop/W4/Open Interaction Shop")]
        public static void OpenShop()
        {
            if(EditorApplication.isPlaying) { Debug.LogWarning("Stop Play Mode before opening the shop."); return; }
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene("Assets/Scenes/Shop_Main.unity");
        }

        [MenuItem("Doll Shop/W3/Prepare Shared Assets")]
        public static void PrepareAssets()
        {
            Directory.CreateDirectory("Assets/_Project/Prefabs/UI");
            Directory.CreateDirectory("Assets/_Project/Prefabs/Doll");
            Directory.CreateDirectory("Assets/_Project/Resources");
            AssetDatabase.Refresh();
            var root=new GameObject("UI_SafeAreaRoot",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900); scaler.matchWidthOrHeight=.5f;
            var safe=ShopUi.Box("SafeArea",root.transform,0,0,1,1); safe.gameObject.AddComponent<SafeAreaRoot>();
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/_Project/Prefabs/UI/UI_SafeAreaRoot.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            string registryPath="Assets/_Project/Resources/AssetRegistry.asset";
            var registry=AssetDatabase.LoadAssetAtPath<AssetRegistry>(registryPath);
            if(registry==null) { registry=ScriptableObject.CreateInstance<AssetRegistry>(); AssetDatabase.CreateAsset(registry,registryPath); }
            if(registry.dollVariants.Length==0)
            {
                var doll=GameObject.CreatePrimitive(PrimitiveType.Capsule); doll.name="Doll_Placeholder";
                var prefab=PrefabUtility.SaveAsPrefabAsset(doll,"Assets/_Project/Prefabs/Doll/Doll_Placeholder.prefab");
                UnityEngine.Object.DestroyImmediate(doll);
                registry.dollVariants=new[]{new AssetRegistry.DollVariantEntry{key="VAR_RABBIT_01",prefab=prefab},new AssetRegistry.DollVariantEntry{key="VAR_BEAR_01",prefab=prefab}};
                EditorUtility.SetDirty(registry);
            }
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            AssetDatabase.SaveAssets();
            Debug.Log("W3 shared assets prepared.");
        }

        [MenuItem("Doll Shop/W3/Build Android Development APK")]
        public static void BuildAndroidDevelopment()
        {
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
                throw new InvalidOperationException("Install Android Build Support, SDK, NDK and OpenJDK in Unity Hub.");
            PrepareAssets();
            Directory.CreateDirectory("Builds/Android");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
                locationPathName="Builds/Android/DollShop-W3-Development.apk", target=BuildTarget.Android,
                options=BuildOptions.Development });
            if(report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException("Android build failed. See Editor.log.");
        }
    }
}
