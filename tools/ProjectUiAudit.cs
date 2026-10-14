using System;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class ProjectUiAudit {
 static ProjectUiAudit(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("ProjectUiAudit",false)){SessionState.SetBool("ProjectUiAudit",false);try{MatchCompactChecks.Run();Debug.Log("PROJECT UI AUDIT PASS: boot/login/server/character/tutorial/lobby/match/result suites");EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}};}
 public static void Run(){
  if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA required");
  BootStateChecks.Run(); LoginModuleChecks.Run(); ServerListChecks.Run(); CharacterCompactChecks.Run(); TrainingStatesRender.Run(); LobbyCompactChecks.Run(); LobbyRenderChecks.Run(); ResultContractChecks.Run();
  SessionState.SetBool("ProjectUiAudit",true);EditorApplication.isPlaying=true;
 }
}
