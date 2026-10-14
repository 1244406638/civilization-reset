using System;
using System.Collections;
using CivilizationReset;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] public static class PlayerArtChecks {
 static PlayerArtChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("PlayerArtChecks",false)){SessionState.SetBool("PlayerArtChecks",false);new GameObject("Player Art QA").AddComponent<PlayerArtRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated only");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Show();SessionState.SetBool("PlayerArtChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class PlayerArtRunner:MonoBehaviour {
 float now;int checks;BossAnimation atlas;bool flip;
 void Check(bool ok,string why){if(!ok)throw new Exception(why);checks++;}
 IEnumerator Start(){
  atlas=new BossAnimation(()=>now);foreach(var name in new[]{"M001","F001"}){var a=atlas.Load(name);Check(a!=null&&a.frames.Length==8,name);foreach(var f in a.frames)Check(f.pivot_x>=0&&f.pivot_x<=f.w&&f.pivot_y==f.h,"feet anchors");}
  Check(Resources.Load<Texture2D>("WorldArt/M001-floor-v1")!=null,"floor loaded");
  Check(Resources.Load<Texture2D>("WorldArt/M001-props-v1")!=null,"props loaded");Check(JsonUtility.FromJson<BossAnimation.Atlas>(Resources.Load<TextAsset>("WorldArt/M001-props-v1").text).frames.Length==8,"props frames");
  var motion=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="self",x=6000,y=6000},visible=new RoomMapView.Actor[0]};
  var game=new RoomGameplay.State{self=new RoomGameplay.Self{alive=true,role_epoch=1,hide_state="none"},visible=new RoomGameplay.Visible[0]};
  var p=new PlayerAnimation(()=>now);p.Receive(motion,game);Check(p.Sample("self")==0,"idle");
  now=.1f;motion.self.x+=100;p.Receive(motion,game);Check(p.Sample("self")==1||p.Sample("self")==2,"walk");
  now=.11f;p.Receive(motion,game);Check(p.Sample("self")==1,"duplicate snapshot does not force idle");
  now=.16f;motion.self.x+=100;p.Receive(motion,game);Check(p.Sample("self")==1,"walk phase not restarted by movement");
  now=.27f;motion.self.x+=100;p.Receive(motion,game);Check(p.Sample("self")==0,"neutral contact between strides");
  now=.37f;motion.self.x+=100;p.Receive(motion,game);Check(p.Sample("self")==2,"opposite stride in same walk");
  now=.54f;p.Receive(motion,game);Check(p.Sample("self")==0,"stopped snapshots settle to idle");
  now=.6f;motion.self.x+=100;p.Receive(motion,game);Check(p.Sample("self")==1,"new walk starts at first stride");
  foreach(bool male in new[]{false,true})foreach(int frame in new[]{1,2}){var right=CosmeticArt.BodyOffset(male,frame,false);var left=CosmeticArt.BodyOffset(male,frame,true);Check(Mathf.Abs(right.x+left.x)<.00001f&&right.y==left.y,"body and outfit mirrored correction");}
  now=.65f;game.self.pending_attack=true;p.Receive(motion,game);Check(p.Sample("self")==3,"attack interrupts running immediately");game.self.pending_attack=false;
  now=0;p=new PlayerAnimation(()=>now);p.Receive(motion,game);
  game.self.pending_attack=true;now=.2f;p.Receive(motion,game);Check(p.Sample("self")==3,"windup");now=4;Check(p.Sample("self")==3,"no premature strike");
  now=4.1f;p.Receive(motion,game);now=4.2f;game.self.pending_attack=false;p.Receive(motion,game);Check(p.Sample("self")==4,"server release");
  game.self.pending_attack=true;now=4.3f;p.Receive(motion,game);game.self.pending_attack=false;game.self.role_epoch++;now=4.4f;p.Receive(motion,game);Check(p.Sample("self")==0,"role cancellation no strike");
  game.self.interaction_remaining_ms=300;p.Receive(motion,game);Check(p.Sample("self")==5,"interact");game.self.interaction_remaining_ms=0;
  game.self.hide_state="hidden";p.Receive(motion,game);Check(p.Sample("self")==6,"hide");game.self.hide_state="none";
  game.self.pending_attack=true;p.Receive(motion,game);game.self.pending_attack=false;game.self.stone_remaining_ms=1000;p.Receive(motion,game);int stone=p.Sample("self");now+=.2f;Check(p.Sample("self")==stone,"stone holds pose");
  game.self.stone_remaining_ms=0;motion.self.x+=100;p.Receive(motion,game);p.SetActive(false);int held=p.Sample("self");now+=1;p.Receive(motion,game);Check(p.Sample("self")==held,"pause holds");p.SetActive(true);
  now+=1;Check(p.Sample("self")==0,"stale walk stops");game.self.alive=false;p.Receive(motion,game);Check(p.Sample("self")==7,"defeat");p.Receive(null,null);Check(p.Sample("self")==0,"clears absent actors");
  foreach(bool mirrored in new[]{false,true}){flip=mirrored;yield return new WaitForSecondsRealtime(.4f);ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../player-art-"+(flip?"left":"right")+".png");yield return new WaitForEndOfFrame();yield return null;}
  Debug.Log("PLAYER ART PASS: "+checks+" assertions, both orientations");EditorApplication.Exit(0);
 }
 void OnGUI(){if(atlas==null)return;GUI.depth=-10000;GUI.color=new Color(.10f,.14f,.19f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;var labels=new[]{"idle","walk A","walk B","prepare","strike","interact","hide","defeat"};float w=Screen.width/8f,h=Screen.height/2f;for(int row=0;row<2;row++)for(int i=0;i<8;i++){GUI.Label(new Rect(i*w+4,row*h+5,w,30),labels[i]);atlas.DrawFrame(row==0?"M001":"F001",i,flip,new Vector2((i+.5f)*w,(row+1)*h-20),Mathf.Min(h-55,w*1.25f));}}
}
