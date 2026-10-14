// Isolated Editor rendering only. Synthetic states never enter the production game.
using System;
using System.Collections;
using System.Reflection;
using CivilizationReset;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad] public static class RoomVisualChecks
{
    static RoomVisualChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("RoomVisualChecks",false)){SessionState.SetBool("RoomVisualChecks",false);new GameObject("Visual QA").AddComponent<RoomVisualRunner>();}};}
    public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");SessionState.SetBool("RoomVisualChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class RoomVisualRunner:MonoBehaviour
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    RoomPreviewPage page;RoomMapView map;int checks;
    void Set(string name,object value){typeof(RoomPreviewPage).GetField(name,Flags).SetValue(page,value);}
    void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
    void Size(int w,int h){
        var assembly=typeof(Editor).Assembly;var sizes=assembly.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizes);
        var instance=singleton.GetProperty("instance").GetValue(null,null);var group=sizes.GetMethod("GetGroup").Invoke(instance,new object[]{0});
        var type=assembly.GetType("UnityEditor.GameViewSize");var kind=assembly.GetType("UnityEditor.GameViewSizeType");
        var size=Activator.CreateInstance(type,new object[]{Enum.ToObject(kind,1),w,h,"Room QA "+w});group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
        int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
        var view=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));view.position=new Rect(0,0,w+20,h+70);
        view.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(view,count-1,null);view.Show();
    }
    IEnumerator Start(){
        var decoded=JsonUtility.FromJson<RoomGameplay.State>("{\"submit_points\":[{\"id\":\"submit:B\",\"room\":\"B\",\"x\":27000,\"y\":9000}],\"survey_points\":[]}");
        Check(decoded.submit_points.Length==1&&decoded.submit_points[0].room=="B"&&decoded.submit_points[0].x==27000,"submission wire fields deserialize without position loss");
        var objective=new RoomGameplay.Objective{type="O003",state="ready",current_count=3,required_count=3};
        Check(RoomGameplay.ObjectiveText(objective).Contains("02:00"),"unpublished submission timing is remaining clock");
        Check(RoomGameplay.ObjectiveText(objective,new[]{new RoomGameplay.GoalPoint{room="B"},new RoomGameplay.GoalPoint{room="K"}}).Contains("B / K"),"published server rooms guide submission");
        Check(RoomGameplay.ObjectiveText(objective,null,110).Contains("同步中"),"missing published points never repeat future timing");
        objective.state="accepted";Check(RoomGameplay.ObjectiveText(objective).Contains("继续存活"),"accepted objective still requires survival");
        Check(LootArt.Index("memory",null)==-1&&LootArt.Index("health",null)==1&&LootArt.Index("box",null)==2,"memory retains reference art; generated icons supplement other loot");
        Check(LootArt.Index("relic","RV01")==3&&LootArt.Index("relic","RV02")==4&&LootArt.Index("relic","RV03")==5,"three distinct relic icons");
        Check(LootArt.Index("unknown",null)==-1&&LootArt.Index("relic","unknown")==-1,"unknown loot uses fallback");
        var miniArea=typeof(RoomPreviewPage).GetMethod("HudMiniMapArea",BindingFlags.Static|BindingFlags.NonPublic);
        foreach(var frame in new[]{new Rect(10,20,100,100),new Rect(10,20,154,138)}){
            var inner=(Rect)miniArea.Invoke(null,new object[]{frame});
            Check(Mathf.Abs(inner.width/inner.height-1.8f)<.001f,"local map preserves world aspect");
            Check(inner.xMin>=frame.x+9.99f&&inner.xMax<=frame.xMax-9.99f&&inner.yMax<=frame.yMax-25.99f,"local map stays inside border and above caption");
        }
        float now=0;var motion=new RoomMapView(()=>now);
        Func<float,float,RoomMapView.Motion> pose=(x,y)=>new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="smooth",x=x,y=y}};
        motion.State=pose(9000,8000);now=.2f;motion.State=pose(9720,8000);now=.3f;
        Check(Mathf.Abs(motion.DisplayPosition(motion.State.self).x-9360)<1,"intermediate render frame is between received positions");
        Check(motion.State.self.x==9720,"presentation does not overwrite authority");
        now=1;Check(motion.DisplayPosition(motion.State.self).x==9720,"missing packets never extrapolate");
        motion.State=pose(10440,8000);Check(motion.DisplayPosition(motion.State.self).x==10440,"long packet gap snaps safely");
        now=1.2f;motion.State=pose(11160,8000);motion.SetPresentationActive(false);now=1.3f;Check(motion.DisplayPosition(motion.State.self).x==11160,"pause/freeze finishes correction and holds authoritative pose");
        motion.State=null;Check(((System.Collections.IDictionary)typeof(RoomMapView).GetField("display",Flags).GetValue(motion)).Count==0,"reset clears presentation history");
        foreach(int fps in new[]{30,60,120}){
            now=0;var stream=new RoomMapView(()=>now);stream.State=pose(9000,8000);float prior=9000,maxStep=0;bool monotonic=true;
            for(int frame=1;frame<=fps;frame++){now=frame/(float)fps;if(frame%(fps/5)==0)stream.State=pose(9000+frame/(fps/5)*720,8000);float current=stream.DisplayPosition(stream.State.self).x;maxStep=Mathf.Max(maxStep,current-prior);monotonic&=current>=prior&&current<=stream.State.self.x;prior=current;}
            Check(monotonic&&maxStep<=3600f/fps+2,"bounded smooth movement at "+fps+" render fps");
        }
        now=0;var blocked=new RoomMapView(()=>now);var wall=Array.Find(blocked.Map.walls,w=>w.x>1000&&w.w<w.h&&w.w<900);float wallY=wall.y+wall.h/2;
        blocked.State=pose(wall.x-400,wallY);now=.2f;blocked.State=pose(wall.x+wall.w+400,wallY);now=.3f;
        Check(blocked.DisplayPosition(blocked.State.self).x==blocked.State.self.x,"wall-crossing interpolation snaps rather than drawing through wall");
        now=0;var enemies=new RoomMapView(()=>now);
        Func<float,string,RoomGameplay.State> guard=(x,phase)=>new RoomGameplay.State{npcs=new[]{new RoomGameplay.Npc{id="guard",x=x,y=8000,state=phase,aim_x=1}}};
        enemies.Gameplay=guard(9000,"chase");now=.2f;enemies.Gameplay=guard(9500,"chase");now=.3f;
        Check(Mathf.Abs(enemies.NpcPosition(enemies.Gameplay.npcs[0]).x-9250)<1,"NPC renders intermediate positions");
        Check(enemies.Gameplay.npcs[0].x==9500,"NPC rendering preserves authority");
        enemies.Gameplay=guard(9500,"chase");now=.4f;
        Check(Mathf.Abs(enemies.NpcPosition(enemies.Gameplay.npcs[0]).x-9500)<1,"duplicate NPC snapshot does not postpone arrival");
        now=0;var obstacleView=new RoomMapView(()=>now);
        obstacleView.Map.walls=new RoomMapView.Box[0];
        obstacleView.Map.obstacles=new[]{new RoomMapView.Box{x=9200,y=7600,w=100,h=800}};
        obstacleView.State=pose(8800,8000);now=.2f;obstacleView.State=pose(9700,8000);
        Check(obstacleView.DisplayPosition(obstacleView.State.self).x==9700,"actor correction does not interpolate through configured obstacle");
        now=0;obstacleView.Gameplay=guard(8800,"chase");now=.2f;obstacleView.Gameplay=guard(9700,"chase");
        Check(obstacleView.NpcPosition(obstacleView.Gameplay.npcs[0]).x==9700,"NPC correction does not interpolate through configured obstacle");
        now=.4f;enemies.Gameplay=guard(9600,"telegraph");Check(enemies.NpcPosition(enemies.Gameplay.npcs[0]).x==9600,"telegraph immediately anchors to authoritative origin");
        now=1;Check(enemies.NpcPosition(enemies.Gameplay.npcs[0]).x==9600,"NPC missing packets never extrapolate");
        foreach(var direction in new[]{Vector2.right,Vector2.up,Vector2.left,Vector2.down}){
            Check(RoomMapView.InSector(direction.x*1000,direction.y*1000,direction,1200,100),"forward point inside cone");
            Check(!RoomMapView.InSector(-direction.x*1000,-direction.y*1000,direction,1200,100),"behind point outside cone");
            Check(!RoomMapView.InSector(direction.x*1201,direction.y*1201,direction,1200,100),"cone respects radius");
            var texture=(Texture2D)typeof(RoomMapView).GetMethod("Sector",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{direction,100f});
            Check(texture.GetPixel(48+(int)(direction.x*30),48+(int)(direction.y*30)).a>0,"texture world direction matches hit sector");
            Check(texture.GetPixel(48-(int)(direction.x*30),48-(int)(direction.y*30)).a==0,"texture rear is transparent");
            Check(texture.GetPixel(48+(int)(direction.x*46),48+(int)(direction.y*46)).a>.9f,"danger rim contrasts with light floor");
        }
        page=new GameObject("Synthetic room").AddComponent<RoomPreviewPage>();page.enabled=false;
        map=new RoomMapView();map.Appearances["self"]="appearance_female_01";map.Appearances["other"]="appearance_male_01";
        map.State=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="self",x=9000,y=8000},visible=new[]{new RoomMapView.Actor{actor_id="other",x=11000,y=8000}}};
        map.Gameplay=new RoomGameplay.State{self=new RoomGameplay.Self{health=2,alive=true,role="pursuer",hide_state="none",context=new RoomGameplay.Context{id="task",kind="public"}},visible=new[]{new RoomGameplay.Visible{actor_id="other",health=3,alive=true}},npcs=new[]{new RoomGameplay.Npc{x=12500,y=10500,state="telegraph",aim_x=-1}},items=new[]{new RoomGameplay.Point{x=9000,y=6000,kind="memory"}}};
        Set("mapView",map);Set("spectatorMap",new RoomMapView());Set("font",Resources.Load<Font>("GameUI/PrototypeChinese"));Set("connected",true);
        map.Gameplay.nodes=new[]{new RoomGameplay.Node{id="task",room="A",x=7500,y=7000}};
        map.Gameplay.self.objective=new RoomGameplay.Objective{type="O003",state="ready",current_count=3,required_count=3};
        Check(map.SubmissionGuide()==null,"no route to unpublished submission points");
        map.Gameplay.submit_points=new[]{new RoomGameplay.GoalPoint{room="L"}};
        Check(map.SubmissionGuide()!=null&&map.SubmissionGuide().Contains("经门口"),"submission route uses connected rooms");
        map.Gameplay.submit_points=new[]{new RoomGameplay.GoalPoint{room="A"}};
        Check(map.SubmissionGuide().Contains("长按3秒"),"same room directs to submission interaction");
        map.Gameplay.self.objective.state="accepted";Check(map.SubmissionGuide()==null,"accepted objective stops submission navigation");
        map.Gameplay.self.objective.state="ready";
        var field=typeof(RoomPreviewPage).GetField("snapshot",Flags);field.SetValue(page,JsonUtility.FromJson("{\"room\":{\"status\":\"started\",\"seats\":[]},\"timeline\":{\"remaining_ms\":231000}}",field.FieldType));
        Set("confirmLeave",true);Check(!(bool)typeof(RoomPreviewPage).GetMethod("CanAct",Flags).Invoke(page,null),"leave confirmation blocks direct gameplay intents");Set("confirmLeave",false);var allowed=typeof(RoomPreviewPage).GetMethod("HudCanAttack",Flags);Check((bool)allowed.Invoke(page,null),"pursuer attack allowed");map.Gameplay.self.cooldown_remaining_ms=500;Check(!(bool)allowed.Invoke(page,null),"cooldown disables HUD attack");map.Gameplay.self.cooldown_remaining_ms=0;map.Gameplay.self.stone_remaining_ms=1000;Check(!(bool)allowed.Invoke(page,null),"stone disables HUD attack");map.Gameplay.self.stone_remaining_ms=0;map.Gameplay.self.role="survivor";Check(!(bool)allowed.Invoke(page,null),"survivor cannot attack");map.Gameplay.self.role="pursuer";map.Gameplay.frozen=true;Check(!(bool)allowed.Invoke(page,null),"frozen cannot attack");map.Gameplay.frozen=false;Set("connected",false);Check(!(bool)allowed.Invoke(page,null),"disconnected cannot attack");Set("connected",true);Set("details",true);Check(!(bool)allowed.Invoke(page,null),"details blocks HUD attack");Set("details",false);
        var attackIntent=typeof(RoomPreviewPage).GetMethod("QueueAttack",Flags);
        var interactIntent=typeof(RoomPreviewPage).GetMethod("QueueInteract",Flags);
        var queuedField=typeof(RoomPreviewPage).GetField("queuedAction",Flags);
        foreach(string blockedState in new[]{"stone","hidden","windup","cooldown","not-enabled"}){
            var self=map.Gameplay.self;self.stone_remaining_ms=blockedState=="stone"?1000:0;self.hide_state=blockedState=="hidden"?"hidden":"none";
            self.pending_attack=blockedState=="windup";self.cooldown_remaining_ms=blockedState=="cooldown"?500:0;self.attack_enabled_tick=blockedState=="not-enabled"?100000:0;
            attackIntent.Invoke(page,null);Check(queuedField.GetValue(page)==null,"direct attack rejects "+blockedState);
        }
        map.Gameplay.self.attack_enabled_tick=0;map.Gameplay.self.context=null;
        Check(!(bool)typeof(RoomPreviewPage).GetMethod("HudCanInteract",Flags).Invoke(page,null),"no target disables interaction");
        interactIntent.Invoke(page,null);Check(queuedField.GetValue(page)==null,"no target queues no interaction");
        attackIntent.Invoke(page,null);Check(((string)queuedField.GetValue(page)).Contains("action.attack"),"attack remains available without interaction target");Set("queuedAction",null);Set("awaitingAction",false);
        map.Gameplay.self.hide_state="hidden";map.Gameplay.self.hide_id="hide-demo";
        interactIntent.Invoke(page,null);Check(((string)queuedField.GetValue(page)).Contains("cancel"),"hidden actor can leave without context");Set("queuedAction",null);Set("awaitingAction",false);
        map.Gameplay.self.hide_state="none";map.Gameplay.self.hide_id=null;map.Gameplay.self.context=new RoomGameplay.Context{id="task",kind="public"};
        map.Gameplay.self.stone_remaining_ms=1000;interactIntent.Invoke(page,null);Check(queuedField.GetValue(page)==null,"direct interaction rejects stone");map.Gameplay.self.stone_remaining_ms=0;
        map.Gameplay.self.pending_attack=true;interactIntent.Invoke(page,null);Check(queuedField.GetValue(page)==null,"windup cannot start interaction");map.Gameplay.self.pending_attack=false;
        var begin=typeof(RoomPreviewPage).GetMethod("BeginHeldInteraction",Flags);var release=typeof(RoomPreviewPage).GetMethod("ReleaseHeldInteraction",Flags);var flush=typeof(RoomPreviewPage).GetMethod("FlushInteractionRelease",Flags);
        foreach(var kind in new[]{"public","survey","submit","memory"}){
            map.Gameplay.self.context=new RoomGameplay.Context{id="hold-target",kind=kind};
            begin.Invoke(page,new object[]{1});var command=(string)typeof(RoomPreviewPage).GetField("queuedAction",Flags).GetValue(page);
            Check(command.Contains("begin")&&command.Contains("hold-target"),"hold starts intent only: "+kind);
            release.Invoke(page,null);flush.Invoke(page,null);
            Check((string)typeof(RoomPreviewPage).GetField("queuedAction",Flags).GetValue(page)==command,"release waits for pending begin: "+kind);
            Set("queuedAction",null);Set("awaitingAction",false);flush.Invoke(page,null);
            command=(string)typeof(RoomPreviewPage).GetField("queuedAction",Flags).GetValue(page);
            Check(command.Contains("cancel")&&!command.Contains("complete"),"release sends cancel, never completion: "+kind);
            Set("queuedAction",null);Set("awaitingAction",false);
        }
        map.Gameplay.self.context=new RoomGameplay.Context{id="A-1",kind="hide"};begin.Invoke(page,new object[]{2});
        Check(typeof(RoomPreviewPage).GetField("heldTarget",Flags).GetValue(page)==null,"short hide interaction is not held");Set("queuedAction",null);Set("awaitingAction",false);
        map.Gameplay.self.context=new RoomGameplay.Context{id="task",kind="public"};
        Check(RoomMapView.LootCaption(new RoomGameplay.Point{kind="memory",amount=7})=="记忆碎片 +7","memory label uses server amount, including transferred drops");
        Check(map.ActorArt("self")=="sprite_female"&&map.ActorArt("other")=="sprite_male","appearance mapping");
        var facing=new RoomMapView();
        facing.State=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="self",x=100},visible=new[]{new RoomMapView.Actor{actor_id="other",x=200}}};
        facing.State=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="self",x=90},visible=new[]{new RoomMapView.Actor{actor_id="other",x=190}}};
        Check(facing.FacesLeft("self")&&facing.FacesLeft("other"),"authoritative horizontal movement turns both actors left");
        facing.State=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="self",x=90,y=10}};
        Check(facing.FacesLeft("self")&&!facing.FacesLeft("other"),"vertical motion retains facing; invisible actor history removed");
        facing.State=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="self",x=95,y=10}};Check(!facing.FacesLeft("self"),"rightward movement turns right");
        facing.State=null;Check(!facing.FacesLeft("self"),"disconnect/reset clears cached facing");
        typeof(RoomMapView).GetField("dragging",Flags).SetValue(map,true);typeof(RoomMapView).GetField("joystick",Flags).SetValue(map,Vector2.right);
        Check(map.Direction(false)==Vector2.zero&&!(bool)typeof(RoomMapView).GetField("dragging",Flags).GetValue(map),"disabled world input clears held joystick");
        foreach(var name in new[]{"sprite_male","sprite_female","sprite_sentry","health_full","health_empty","joystick_base","joystick_knob","target_ring","status_petrified","icon_attack","memory_fragment","hud_player","hud_step","hud_task","tutorial_callout","action_ring_normal","action_ring_pressed","icon_hand","icon_shield","btn_secondary_normal"})Check(map.Art(name)!=null,"missing art "+name);
        foreach(bool leftHand in new[]{false,true}){SettingsRuntime.LeftHanded=leftHand;
        foreach(var bounds in new[]{new Vector2(640,360),new Vector2(1280,720)}){var method=typeof(RoomPreviewPage).GetMethod("HudActionRect",BindingFlags.Static|BindingFlags.NonPublic);var a=(Rect)method.Invoke(null,new object[]{bounds.x,bounds.y,true});var b=(Rect)method.Invoke(null,new object[]{bounds.x,bounds.y,false});Check(!a.Overlaps(b)&&a.width>=44&&b.width>=44&&a.xMin>=0&&b.xMin>=0&&a.xMax<=bounds.x&&b.xMax<=bounds.x&&a.yMax<=bounds.y-16,"HUD actions in bounds and separated");}
        foreach(var dimensions in new[]{new Vector2Int(1280,720),new Vector2Int(640,360)}){
            Size(dimensions.x,dimensions.y);yield return new WaitForSecondsRealtime(.8f);
            foreach(var state in new[]{"memory-visible","memory-picked","normal","stone","hidden","left","attack","map","details","boss-charge","boss-search","boss-break","doors-intact","doors-broken","leave-confirm","disconnected"}){
                Set("confirmLeave",state=="leave-confirm");Set("connected",state!="disconnected");map.State=new RoomMapView.Motion{self=new RoomMapView.Actor{actor_id="self",x=state=="left"?8900:9000,y=8000},visible=map.State.visible};
                map.Gameplay.self.stone_remaining_ms=state=="stone"?1200:0;map.Gameplay.self.hide_state=state=="hidden"?"hidden":"none";
                map.Gameplay.self.pending_attack=state=="attack";
                map.Gameplay.submit_points=new[]{new RoomGameplay.GoalPoint{id="submit:A",room="A",x=11500,y=8000}};
                map.Gameplay.survey_points=new[]{new RoomGameplay.GoalPoint{id="survey:A",room="A",x=7000,y=7000}};
                map.Gameplay.items=state=="memory-picked"?new RoomGameplay.Point[0]:new[]{new RoomGameplay.Point{id="memory-demo",x=11000,y=9500,kind="memory",amount=2}};
                map.Gameplay.self.memory=state=="memory-picked"?2:0;
                if(state.StartsWith("boss-")){map.Bots.Add("other");map.Gameplay.boss_phase=new RoomGameplay.BossPhase{candidate_id="B001",state="chase",scan_warning_ms=1800};map.Gameplay.npcs=new[]{new RoomGameplay.Npc{id="boss:test",kind="boss",boss_id=state=="boss-charge"?"B001":state=="boss-search"?"B002":"B003",x=12500,y=9000,aim_x=-1,state=state=="boss-charge"?"charge_warning":state=="boss-search"?"search":"break",range=8000,width=2000,angle=100,marker_x=10500,marker_y=9500}};}
                else {map.Gameplay.boss_phase=null;map.Gameplay.npcs=new[]{new RoomGameplay.Npc{id="patrol",kind="patrol",x=12500,y=10500,state="telegraph",aim_x=-1}};}
                map.Gameplay.decorative_doors=new[]{new RoomGameplay.Decoration{id="demo-door",x=state=="doors-intact"?9000:11500,y=state=="doors-intact"?7600:8500,destroyed=state=="doors-broken"}};
                map.Gameplay.self.hunt_hint=state=="map"?new RoomGameplay.Hint{room="B",expires=12000}:null;
                map.Gameplay=map.Gameplay;
                typeof(RoomMapView).GetProperty("FullMap").SetValue(map,state=="map",null);Set("details",state=="details");
                if(state=="doors-broken")yield return new WaitForSecondsRealtime(.4f);
                yield return null;ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../room-feedback-"+dimensions.x+"-"+state+(leftHand?"-layout-left":"")+".png");yield return new WaitForEndOfFrame();yield return null;
            }
        }
        }SettingsRuntime.LeftHanded=false;Size(1280,720);Debug.Log("ROOM VISUAL PASS: "+checks+" resource/state assertions, 64 synthetic captures; no build");EditorApplication.Exit(0);
    }
    void OnGUI(){if(page)typeof(RoomPreviewPage).GetMethod("OnGUI",Flags).Invoke(page,null);}
}
