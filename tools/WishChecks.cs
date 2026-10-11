using System;using System.Collections;using System.Reflection;using CivilizationReset;using UnityEditor;using UnityEngine;
[InitializeOnLoad] public static class WishChecks {
 static WishChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("WishChecks",false)){SessionState.SetBool("WishChecks",false);new GameObject("Wish QA").AddComponent<WishRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");if(WishPanel.Length("😀愿望")!=3||WishPanel.Length("")!=0)throw new Exception("Unicode count");Debug.Log("FD23 UNICODE CHECK PASS 2");SessionState.SetBool("WishChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class WishRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 IEnumerator Start(){foreach(int width in new[]{1280,640}){var helper=new GameObject("Size").AddComponent<RoomVisualRunner>();helper.enabled=false;typeof(RoomVisualRunner).GetMethod("Size",F).Invoke(helper,new object[]{width,width*9/16});Destroy(helper);yield return new WaitForSecondsRealtime(.5f);var p=new GameObject("Wishes fixture").AddComponent<WishPanel>();typeof(WishPanel).GetField("owner",F).SetValue(p,this);typeof(WishPanel).GetField("draft",F).SetValue(p,"希望下次可以听小满讲更多展品背后的故事。");yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd23-wish-"+width+".png");yield return new WaitForSecondsRealtime(.3f);Destroy(p.gameObject);yield return null;}Debug.Log("FD23 WISH CAPTURE PASS 2");EditorApplication.Exit(0);}
}
