using System;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class UICompleteReview {
 static int failures;
 static UICompleteReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("UICompleteMatch",false)){SessionState.SetBool("UICompleteMatch",false);EditorApplication.delayCall+=()=>{Check("MatchCompactChecks",MatchCompactChecks.Run);EditorApplication.Exit(failures==0?0:1);};}};}
 static void Check(string name,Action test){try{test();Debug.Log("UI_REVIEW PASS "+name);}catch(Exception e){failures++;Debug.LogError("UI_REVIEW FAIL "+name+" "+e);}}
 public static void Run(){
 if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");
 var runtime=new GameObject("Bundled assets render fixture").AddComponent<CivilizationReset.Content.ContentRuntime>();
 typeof(CivilizationReset.Content.ContentRuntime).GetField("instance",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).SetValue(null,runtime);
 Check("BootStateChecks",BootStateChecks.Run);Check("BootUtilityChecks",BootUtilityChecks.Run);Check("BootTypographyChecks",BootTypographyChecks.Run);
 Check("LoginModuleChecks",LoginModuleChecks.Run);Check("LoginReaderChecks",LoginReaderChecks.Run);Check("ServerListChecks",ServerListChecks.Run);Check("EntryAnnouncementChecks",EntryAnnouncementChecks.Run);
 Check("CharacterCompactChecks",CharacterCompactChecks.Run);Check("AnnouncementVisualChecks",AnnouncementVisualChecks.Run);Check("TrainingStatesRender",TrainingStatesRender.Run);
 Check("LobbyRenderChecks",LobbyRenderChecks.Run);Check("LobbyCompactChecks",LobbyCompactChecks.Run);Check("WorldProgressChecks",WorldProgressChecks.Run);
 EditorApplication.Exit(failures==0?0:1);
 }
 public static void Training(){
 if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");
 var runtime=new GameObject("Bundled training render fixture").AddComponent<CivilizationReset.Content.ContentRuntime>();
 typeof(CivilizationReset.Content.ContentRuntime).GetField("instance",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).SetValue(null,runtime);
 Check("TrainingStatesRender",TrainingStatesRender.Run);EditorApplication.Exit(failures==0?0:1);
 }
 public static void Match(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");SessionState.SetBool("UICompleteMatch",true);EditorApplication.isPlaying=true;}
}
