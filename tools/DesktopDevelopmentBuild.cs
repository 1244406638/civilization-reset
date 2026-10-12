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
public static class DesktopDevelopmentBuild {
 private static bool trainingValidation;
 private static bool flowValidation;
 private static bool wishValidation;
 public static void RunWishRecoveryValidation(){wishValidation=true;flowValidation=true;trainingValidation=true;Run();}
 public static void RunFlowValidation(){flowValidation=true;trainingValidation=true;Run();}
 public static void RunTrainingValidation(){trainingValidation=true;Run();}
 public static void Run(){
  if(!Path.GetFullPath(Application.dataPath).Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Build only in isolated artifacts project");
  if(trainingValidation){File.WriteAllText("Assets/Resources/ServiceEndpoint.json","{\"editor_base_url\":\"http://127.0.0.1:8790\",\"player_base_url\":\"\"}");AssetDatabase.Refresh();}
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var canvas=new GameObject("Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
  var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
  new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
  var page=new GameObject("Boot",typeof(RectTransform),typeof(BootPage));page.transform.SetParent(canvas.transform,false);var rect=page.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
  EditorSceneManager.SaveScene(scene,"Assets/DesktopEntry.unity");
  PlayerSettings.companyName="CivilizationResetQA";PlayerSettings.productName="DesktopEntryQA";PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);PlayerSettings.insecureHttpOption=InsecureHttpOption.DevelopmentOnly;PlayerSettings.runInBackground=true;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
  if(trainingValidation)PlayerSettings.productName="TrainingFlowQA";
  if(flowValidation)PlayerSettings.productName=wishValidation?"WishRecoveryQA":"EndToEndFlowQA";
  string output=Path.GetFullPath(trainingValidation?"../desktop-training-check/CivilizationResetQA.exe":"../desktop-entry/CivilizationResetQA.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
  if(flowValidation){output=Path.GetFullPath("../desktop-flow-check/CivilizationResetQA.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));}
  var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/DesktopEntry.unity"},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development,extraScriptingDefines=new[]{"CR_DESKTOP_LOCAL_TEST"}});
  Debug.Log("DESKTOP BUILD "+result.summary.result+" errors="+result.summary.totalErrors);EditorApplication.Exit(result.summary.result==BuildResult.Succeeded?0:1);
 }
}
#endif
