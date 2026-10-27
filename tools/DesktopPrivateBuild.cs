#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using CivilizationReset;
public static class DesktopPrivateBuild {
 private static bool privateValidation;
 private static bool delivery;
 private static bool release;
 public static void RunReleaseDelivery(){release=true;delivery=true;Run();}
 public static void RunDelivery(){delivery=true;Run();}
 public static void RunValidation(){privateValidation=true;Run();}
 public static void Run(){
  if(!Path.GetFullPath(Application.dataPath).Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Build only in isolated artifacts project");
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var canvas=new GameObject("Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
  var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
  new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
  var page=new GameObject("Boot",typeof(RectTransform),typeof(BootPage));page.transform.SetParent(canvas.transform,false);var rect=page.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
  EditorSceneManager.SaveScene(scene,"Assets/DesktopEntry.unity");
  PlayerSettings.companyName="CivilizationResetQA";PlayerSettings.productName="CivilizationResetFriends";PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);PlayerSettings.insecureHttpOption=InsecureHttpOption.DevelopmentOnly;PlayerSettings.runInBackground=true;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
  string output=Path.GetFullPath("../desktop-friends/CivilizationReset.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
  if(delivery){output=Path.GetFullPath("../desktop-friends-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"/CivilizationReset.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));}
  if(privateValidation){output=Path.GetFullPath("../desktop-friends-qa/CivilizationReset.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));} var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/DesktopEntry.unity"},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=release?BuildOptions.None:BuildOptions.Development,extraScriptingDefines=privateValidation?new[]{"CR_DESKTOP_INVITE_QA"}:new string[0]});
  Debug.Log("DESKTOP OUTPUT "+output);Debug.Log("DESKTOP BUILD "+result.summary.result+" errors="+result.summary.totalErrors);EditorApplication.Exit(result.summary.result==BuildResult.Succeeded?0:1);
 }
}
#endif
