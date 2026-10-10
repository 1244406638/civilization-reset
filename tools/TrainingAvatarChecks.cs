using System;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class TrainingAvatarChecks {
 public static void Run(){
  if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated only");int n=0;Action<bool,string> check=(ok,msg)=>{if(!ok)throw new Exception(msg);n++;};float now=0;
  foreach(var appearance in new[]{"appearance_male_01","appearance_female_01"}){
   var a=new TrainingAvatar(appearance,()=>now);var s=new TrainingPage.State{runtime_id="a",step=4,alive=true,bot_health=3,x=100,y=100,enemy_x=50,phase="attack"};
   a.Receive(s);check(a.Frame(s,new Vector2(100,100),true)==0,"idle");now+=.1f;a.Receive(s);int walk=a.Frame(s,new Vector2(90,100),true);check(walk==1||walk==2,"walk");check(a.FacesLeft,"left movement");
   s.phase="stone";a.Receive(s);check(a.Frame(s,new Vector2(90,100),true)==walk,"stone freezes pose");now+=.1f;check(a.Frame(s,new Vector2(90,100),true)==walk,"stone remains");
   s.phase="attack";a.Receive(s);a.Frame(s,new Vector2(90,100),true);s.bot_health=2;now+=.05f;a.Receive(s);check(a.Frame(s,new Vector2(90,100),true)==4,"confirmed strike");check(a.FacesLeft,"strike aims enemy");
   a.Frame(s,new Vector2(90,100),false);now+=1;check(a.Frame(s,new Vector2(90,100),false)==4,"paused frame holds");check(a.Frame(s,new Vector2(90,100),true)==0,"resume no stale release");
   check(a.Frame(s,new Vector2(100,100),true)==0,"stale snapshot no walking");
   s.runtime_id="new";s.bot_health=1;a.Receive(s);check(a.Frame(s,new Vector2(100,100),true)==0,"new runtime no attack replay");
   s.paused=true;a.Receive(s);check(a.Frame(s,new Vector2(100,100),true)==0,"server pause");s.alive=false;check(a.Frame(s,new Vector2(100,100),false)==7,"dead even when not playing");
   var go=new GameObject("avatar test",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));var img=go.GetComponent<Image>();img.rectTransform.sizeDelta=new Vector2(83,124);check(a.Draw(img,s,new Vector2(100,100),false),"atlas renders");check(!img.enabled&&go.GetComponentInChildren<RawImage>()!=null,"safe child graphic");
   var raw=go.GetComponentInChildren<RawImage>();check(Mathf.Abs(raw.rectTransform.anchoredPosition.y-raw.rectTransform.sizeDelta.y+124)<.001f,"feet stay anchored");
   UnityEngine.Object.DestroyImmediate(go);
  }
  Debug.Log("TRAINING AVATAR PASS: "+n+" assertions");
 }
}
