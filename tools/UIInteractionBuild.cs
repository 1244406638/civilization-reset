using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
public static class UIInteractionBuild {
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated only");var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);new GameObject("Offline UI acceptance").AddComponent<UIInteractionHarness>();EditorSceneManager.SaveScene(scene,"Assets/UIInteraction.unity");PlayerSettings.companyName="CivilizationResetQA";PlayerSettings.productName="UIInteractionQA";PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;var path=Path.GetFullPath("../ui-interaction/CivilizationResetQA.exe");Directory.CreateDirectory(Path.GetDirectoryName(path));var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/UIInteraction.unity"},locationPathName=path,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development,extraScriptingDefines=new[]{"CR_DESKTOP_LOCAL_TEST"}});Debug.Log("UI INTERACTION BUILD "+report.summary.result+" errors="+report.summary.totalErrors);EditorApplication.Exit(report.summary.result==BuildResult.Succeeded?0:1);}
}
