// Isolated offline UI operation fixture. Never added to the shipping scene.
using System;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
public sealed class UIInteractionHarness:MonoBehaviour {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;RoomPreviewPage room;CodexPanel codex;bool small;Font font;
 static void Set(object o,string name,object value)=>o.GetType().GetField(name,F).SetValue(o,value);
 void Start(){font=Resources.Load<Font>("GameUI/PrototypeChinese");ShowCodex();}
 void Clear(){if(codex)Destroy(codex.gameObject);if(room)Destroy(room.gameObject);codex=null;room=null;}
 void ShowCodex(){Clear();codex=new GameObject("Offline codex").AddComponent<CodexPanel>();Set(codex,"owner",this);var d=JsonUtility.FromJson<CodexPanel.Detail>(Resources.Load<TextAsset>("CodexFixture").text);d.unlocked=false;d.story_available=true;Set(codex,"detail",d);Set(codex,"showDetail",true);Set(codex,"status","离线操作验收数据；不发送请求、不代表真实图鉴权益。");Set(codex,"catalog",new LobbyView.CodexCatalog{items=new[]{new LobbyView.CodexEntry{entry_id="C006",title=d.title,category="LITERATURE"}}});}
 void ShowRoom(){Clear();room=new GameObject("Offline HUD").AddComponent<RoomPreviewPage>();room.enabled=false;var map=new RoomMapView();map.State=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="fixture",x=9000,y=9000},visible=new RoomMapView.Actor[0]};map.Gameplay=new RoomGameplay.State{self=new RoomGameplay.Self{health=3,alive=true,role="pursuer",hide_state="none",objective=new RoomGameplay.Objective{type="O004",state="active",survey_room_ids=new[]{"B","D"}}}};map.Appearances["fixture"]="appearance_female_01";Set(room,"mapView",map);Set(room,"spectatorMap",new RoomMapView());Set(room,"font",font);Set(room,"connected",true);var f=typeof(RoomPreviewPage).GetField("snapshot",F);f.SetValue(room,JsonUtility.FromJson("{\"room\":{\"status\":\"started\",\"seats\":[]},\"timeline\":{\"remaining_ms\":231000}}",f.FieldType));}
 void Update(){if(Input.GetKeyDown(KeyCode.F1))ShowCodex();if(Input.GetKeyDown(KeyCode.F2))ShowRoom();if(Input.GetKeyDown(KeyCode.F3)){small=!small;Screen.SetResolution(small?640:1280,small?360:720,false);}if(Input.GetKeyDown(KeyCode.F4)&&room)Set(room,"confirmLeave",true);if(Input.GetKeyDown(KeyCode.F12))ScreenCapture.CaptureScreenshot(Application.persistentDataPath+"/ui-operation-"+DateTime.UtcNow.ToString("HHmmss")+".png");}
 void OnGUI(){if(room)typeof(RoomPreviewPage).GetMethod("OnGUI",F).Invoke(room,null);GUI.depth=-900;var style=new GUIStyle(GUI.skin.label){font=font,fontSize=12,normal={textColor=Color.yellow}};GUI.Label(new Rect(4,Screen.height-18,Screen.width-8,18),"离线操作验收  F1图鉴 F2对局HUD F3切换尺寸 F4放弃确认 F12截图",style);}
}
