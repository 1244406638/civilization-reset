using System;
using System.Collections;
using CivilizationReset;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] public static class MapSceneryChecks {
 static MapSceneryChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("MapSceneryChecks",false)){SessionState.SetBool("MapSceneryChecks",false);new GameObject("Map scenery QA").AddComponent<MapSceneryRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated only");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Show();SessionState.SetBool("MapSceneryChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class MapSceneryRunner:MonoBehaviour {
 RoomMapView map;Font font;int checks;string caption;int width=1280,height=720;
 void Check(bool ok,string why){if(!ok)throw new Exception(why);checks++;}
 IEnumerator Start(){
  font=Resources.Load<Font>("GameUI/PrototypeChinese");map=new RoomMapView();
  Check(map.Valid("fd10-development-2"),"map compatibility unchanged");Check(map.Map.obstacles.Length==24,"24 authoritative exhibits");
  foreach(string asset in new[]{"M001-stone-tiles-v3","M001-exhibits-v3"}){var tex=Resources.Load<Texture2D>("WorldArt/"+asset);Check(tex!=null&&tex.width>=1024,"new scenery loaded "+asset);}
  string before=JsonUtility.ToJson(map.Map);
  map.Appearances["self"]="appearance_female_01";
  foreach(int size in new[]{1280,640}){
   width=size;height=size*9/16;
   foreach(var room in map.Map.rooms){
    foreach(bool boundary in new[]{false,true}){
     float x=room.x+(boundary?3000:9000),y=room.y+(boundary?3000:9000);
     caption="M001 / "+room.id+(boundary?" / 墙体与展陈":" / 中央徽纹");
     map.State=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="self",x=x,y=y},visible=new RoomMapView.Actor[0]};
     var loot=new RoomGameplay.Point[6];for(int i=0;i<6;i++)loot[i]=new RoomGameplay.Point{id="item-"+i,kind=i==0?"memory":i==1?"health":i==2?"box":"relic",variant=i>=3?"RV0"+(i-2):null,amount=2,x=x-4000+i*1600,y=y-2400};
     map.Gameplay=new RoomGameplay.State{self=new RoomGameplay.Self{alive=true,health=3,role="pursuer",hide_state="none"},items=loot,npcs=new[]{new RoomGameplay.Npc{id="patrol",kind="patrol",state="telegraph",aim_x=-1,x=x+2200,y=y+500}}};
     yield return null;yield return new WaitForEndOfFrame();
     var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,Screen.height-height,width,height),0,0);tex.Apply();
     System.IO.File.WriteAllBytes(Application.dataPath+"/../../map-v3-"+size+"-"+room.id+(boundary?"-edge":"-center")+".png",tex.EncodeToPNG());Destroy(tex);
     Check(JsonUtility.ToJson(map.Map)==before,"render never changes geometry "+room.id);
    }
   }
  }
  width=1280;height=720;
  var obstacle=map.Map.obstacles[0];
  foreach(bool right in new[]{false,true}){
   map.State=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="self",x=right?obstacle.x+obstacle.w+280:obstacle.x-280,y=obstacle.y+obstacle.h/2},visible=new RoomMapView.Actor[0]};
   map.Gameplay=new RoomGameplay.State{self=new RoomGameplay.Self{alive=true,health=3,role="survivor",hide_state="none"}};
   caption="展台边缘人物遮挡复验";yield return null;yield return new WaitForEndOfFrame();
   ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../exhibit-player-"+(right?"right":"left")+".png");yield return null;
  }
  Debug.Log("MAP SCENERY PASS: "+checks+" checks, 50 captures, geometry unchanged; no build");EditorApplication.Exit(0);
 }
 void OnGUI(){if(map==null)return;GUI.depth=-10000;GUI.color=Color.white;map.Draw(new Rect(0,0,width,height),font,false);GUI.Box(new Rect(10,10,260,32),caption,new GUIStyle(GUI.skin.box){font=font,fontSize=18,normal={textColor=Color.white}});}
}
