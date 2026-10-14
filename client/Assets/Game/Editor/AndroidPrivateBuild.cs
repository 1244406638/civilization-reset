#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace CivilizationReset.EditorTools {
    public static class AndroidPrivateBuild {
        [MenuItem("Civilization Reset/Android/配置朋友内测 APK")]
        public static void Configure(){
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))throw new InvalidOperationException("请先安装当前引擎版本的 Android Build Support、SDK、NDK、OpenJDK。");
            var toolchain=Environment.GetEnvironmentVariable("CR_ANDROID_TOOLCHAIN");
            if(!string.IsNullOrEmpty(toolchain)){
                var settings=Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions",true);
                foreach(var pair in new[]{new[]{"sdkRootPath","SDK"},new[]{"ndkRootPath","NDK/android-ndk-r23b"},new[]{"jdkRootPath","OpenJDK"}}){
                    var path=Path.GetFullPath(Path.Combine(toolchain,pair[1]));if(!Directory.Exists(path))throw new DirectoryNotFoundException(path);
                    var property=settings.GetProperty(pair[0],System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public);
                    if(property==null)throw new InvalidOperationException("Android tool property unavailable: "+pair[0]);property.SetValue(null,path);
                }
            }
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.civilizationreset.friends");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64|AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.bundleVersionCode=2;
            PlayerSettings.Android.forceInternetPermission=true;
            PlayerSettings.Android.useAPKExpansionFiles=false;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.runInBackground=false;
            EditorUserBuildSettings.buildAppBundle=false;EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
            // No custom signing credentials: Unity's development signing is for this closed test only.
            PlayerSettings.Android.useCustomKeystore=false;
            AssetDatabase.SaveAssets();Debug.Log("Android private settings configured: bundled assets, ARMv7/ARM64, landscape, IP TLS.");
        }
        [MenuItem("Civilization Reset/Android/生成朋友内测 APK")]
        public static void Build(){
            Configure();
            var output=Path.GetFullPath("Builds/AndroidFriends/CivilizationReset.apk");Directory.CreateDirectory(Path.GetDirectoryName(output));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/UI01_Boot.scene"},target=BuildTarget.Android,locationPathName=output,options=BuildOptions.Development});
            Debug.Log("ANDROID PRIVATE BUILD "+result.summary.result+" errors="+result.summary.totalErrors);
            if(Application.isBatchMode)EditorApplication.Exit(result.summary.result==BuildResult.Succeeded?0:1);
        }
    }
}
#endif
