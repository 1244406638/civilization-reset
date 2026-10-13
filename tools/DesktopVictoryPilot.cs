#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using CivilizationReset;

// QA input driver only. Reads public map/filtered snapshots and sends intentions.
// No test clock, authority mutation, immunity, result injection or reward write.
public static class DesktopVictoryPilot {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Field(object o,string k)=>o.GetType().GetField(k,F).GetValue(o);
 static Vector2 Pos(RoomMapView m)=>new Vector2(m.State.self.x,m.State.self.y);
 static bool Clear(RoomMapView m,Vector2 a,Vector2 b){
  int steps=Mathf.CeilToInt(Vector2.Distance(a,b)/150);
  for(int i=0;i<=steps;i++){var p=Vector2.Lerp(a,b,steps==0?0:(float)i/steps);
   if(p.x<280||p.y<280||p.x>m.Map.width-280||p.y>m.Map.height-280)return false;
   foreach(var w in m.Map.walls){float dx=p.x-Mathf.Clamp(p.x,w.x,w.x+w.w),dy=p.y-Mathf.Clamp(p.y,w.y,w.y+w.h);if(dx*dx+dy*dy<280*280)return false;}
  }return true;
 }
 static List<Vector2> Route(RoomMapView m,Vector2 a,Vector2 b){
  const int step=1000;int width=(int)m.Map.width/step,height=(int)m.Map.height/step;
  Func<int,Vector2> point=n=>new Vector2((n%width+.5f)*step,(n/width+.5f)*step);
  Func<Vector2,int> cell=p=>Mathf.Clamp((int)(p.y/step),0,height-1)*width+Mathf.Clamp((int)(p.x/step),0,width-1);
  int start=cell(a),end=cell(b);var q=new Queue<int>();var prev=new Dictionary<int,int>();q.Enqueue(start);prev[start]=-1;
  while(q.Count>0&&!prev.ContainsKey(end)){int n=q.Dequeue();foreach(int d in new[]{1,-1,width,-width}){int k=n+d;if(k<0||k>=width*height||Math.Abs(k%width-n%width)>1||prev.ContainsKey(k)||!Clear(m,n==start?a:point(n),k==end?b:point(k)))continue;prev[k]=n;q.Enqueue(k);}}
  if(!prev.ContainsKey(end))return new List<Vector2>();var result=new List<Vector2>{b};for(int n=end;n!=start;n=prev[n])result.Add(n==end?b:point(n));result.Reverse();return result;
 }
 static IEnumerator Move(RoomPreviewPage page,Vector2 direction){
  typeof(RoomPreviewPage).GetField("nextInput",F).SetValue(page,Time.realtimeSinceStartup+2);
  if((bool)Field(page,"connected")&&!(bool)Field(page,"sending"))typeof(RoomPreviewPage).GetMethod("SendMove",F).Invoke(page,new object[]{direction,(int)Field(page,"socketGeneration")});
  yield return new WaitForSecondsRealtime(.05f);
 }
 public static IEnumerator Run(RoomPreviewPage page,RoomMapView map){
  bool storyRun=Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-story-smoke")>=0;
  bool huntRun=Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-hunt-smoke")>=0;
  var searchedStoryRooms=new HashSet<string>();
  var visited=new HashSet<string>();Vector2 goal=Pos(map);var path=new List<Vector2>();float replan=0,nextAction=0,nextTrace=0;string last="";int wander=0;
  while(!map.Gameplay.frozen){
   var g=map.Gameplay;var self=g.self;var p=Pos(map);
   if(!self.alive)throw new Exception("VICTORY ATTEMPT eliminated: "+self.elimination_reason);
   if(!(bool)Field(page,"connected"))throw new Exception("VICTORY ATTEMPT disconnected");
   if(Time.realtimeSinceStartup>=nextTrace){nextTrace=Time.realtimeSinceStartup+15;Debug.Log("VICTORY TRACE pos="+p+" goal="+goal+" hp="+self.health+" memory="+self.memory+" held="+string.Join(",",self.items.Select(x=>x.kind+":"+x.variant)));ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../victory-live.png"));}
   var o=self.objective;string state=o==null?"waiting":o.type+":"+o.state+":"+o.current_count;
   if(state!=last){last=state;Debug.Log("VICTORY OBJECTIVE "+state);}
   if(huntRun&&!string.IsNullOrEmpty(o?.type)&&o.type!="O001")throw new Exception("HUNT ATTEMPT wrong or converted objective: "+o.type);
   var prey=o?.type=="O001"&&o.state=="active"?(map.State.visible??new RoomMapView.Actor[0]).FirstOrDefault(a=>a.actor_id==o.target_actor_id):null;
   if(self.pending_attack||self.stone_remaining_ms>0){yield return Move(page,Vector2.zero);continue;}
   if(prey!=null&&self.role=="pursuer"&&self.cooldown_remaining_ms<=0&&Vector2.Distance(p,new Vector2(prey.x,prey.y))<1150&&Time.realtimeSinceStartup>nextAction){
    yield return Move(page,Vector2.zero);var aim=(new Vector2(prey.x,prey.y)-p).normalized;
    if(aim.sqrMagnitude>.01f){typeof(RoomPreviewPage).GetField("aim",F).SetValue(page,aim);typeof(RoomPreviewPage).GetMethod("QueueAttack",F).Invoke(page,null);Debug.Log("HUNT attack intention toward visible target");}
    nextAction=Time.realtimeSinceStartup+.5f;yield return new WaitForSecondsRealtime(.1f);continue;
   }
   var npcs=g.npcs??new RoomGameplay.Npc[0];var danger=npcs.Where(n=>Vector2.Distance(p,new Vector2(n.x,n.y))<3200&&n.state!="recover").OrderBy(n=>Vector2.Distance(p,new Vector2(n.x,n.y))).FirstOrDefault();
   if(danger!=null){
    Vector2 away=(p-new Vector2(danger.x,danger.y)).normalized,best=Vector2.zero;float score=float.NegativeInfinity;
    for(int i=0;i<16;i++){var v=new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8));if(!Clear(map,p,p+v*1300))continue;
     float value=Vector2.Dot(v,away);if(danger.state=="charge"||danger.state=="charge_warning")value+=Mathf.Abs(Vector2.Dot(v,new Vector2(-danger.aim_y,danger.aim_x)))*2;
     if(value>score){score=value;best=v;}}
    yield return Move(page,best);replan=0;continue;
   }
   if(self.interaction_remaining_ms>0||self.stone_remaining_ms>0){yield return Move(page,Vector2.zero);continue;}
   string kind=self.context?.kind;bool relevant=kind=="memory"&&self.memory<4||kind=="story"&&!self.items.Any(x=>x.kind=="story")||kind=="submit"&&o?.state=="ready"||kind=="survey"&&o?.type=="O004"&&o.state=="active"||kind=="relic"&&o?.type=="O002"&&o.state=="active"&&(g.items??new RoomGameplay.Point[0]).Any(x=>x.id==self.context.id&&x.variant==o.target_variant_id)||kind=="box"&&o?.type=="O003"&&o.state=="active"||kind=="health"&&self.health<3||kind=="public"&&self.memory<4;
   if(relevant&&Time.realtimeSinceStartup>nextAction){yield return Move(page,Vector2.zero);typeof(RoomPreviewPage).GetMethod("QueueInteract",F).Invoke(page,null);nextAction=Time.realtimeSinceStartup+1;yield return new WaitForSecondsRealtime(.15f);continue;}
   if(Time.realtimeSinceStartup>=replan){
    var targets=new List<Tuple<string,Vector2>>();
    if(prey!=null)targets.Add(Tuple.Create(prey.actor_id,new Vector2(prey.x,prey.y)));
    else if(o?.type=="O001"&&o.state=="active"&&!string.IsNullOrEmpty(self.hunt_hint?.room)){var r=map.Map.rooms.First(x=>x.id==self.hunt_hint.room);targets.Add(Tuple.Create("hunt-room",new Vector2(r.x+r.w/2,r.y+r.h/2)));}
    else if(huntRun&&string.IsNullOrEmpty(o?.type))targets.Add(Tuple.Create("hunt-staging",new Vector2(9000,3000)));
    else if(storyRun&&!self.items.Any(x=>x.kind=="story")&&(g.items??new RoomGameplay.Point[0]).Any(x=>x.kind=="story"))foreach(var t in g.items.Where(x=>x.kind=="story"))targets.Add(Tuple.Create(t.id,new Vector2(t.x,t.y)));
    else if(storyRun&&!self.items.Any(x=>x.kind=="story")&&searchedStoryRooms.Count<2){
     foreach(string id in new[]{"C","K"}){var r=map.Map.rooms.First(x=>x.id==id);var anchor=new Vector2(r.x+4500,r.y+4500);if(Vector2.Distance(p,anchor)<1500)searchedStoryRooms.Add(id);if(!searchedStoryRooms.Contains(id))targets.Add(Tuple.Create("story-search-"+id,anchor));}
    }
    else if(self.memory<4&&g.nodes.Any(n=>!n.completed))foreach(var n in g.nodes.Where(n=>!n.completed))targets.Add(Tuple.Create(n.id,new Vector2(n.x,n.y)));
    else if(o?.state=="ready"&&(g.submit_points?.Length??0)>0)foreach(var t in g.submit_points)targets.Add(Tuple.Create(t.id,new Vector2(t.x,t.y)));
    else if(o?.type=="O004"&&o.state=="active")foreach(var id in o.survey_room_ids.Except(o.survey_completed_room_ids??new string[0])){var r=map.Map.rooms.First(x=>x.id==id);targets.Add(Tuple.Create("survey-"+id,new Vector2(r.x+r.w/2,r.y+r.h/2)));}
    else {
     foreach(var t in g.items??new RoomGameplay.Point[0])if(t.kind=="memory"&&self.memory<4||t.kind=="story"&&!self.items.Any(x=>x.kind=="story")||t.kind=="relic"&&o?.type=="O002"&&o.state=="active"&&t.variant==o.target_variant_id||t.kind=="box"&&o?.type=="O003"&&o.state=="active")targets.Add(Tuple.Create(t.id,new Vector2(t.x,t.y)));
     if(targets.Count==0){
      // Explore fixed public development-map anchors; never inspect hidden actors/items.
      foreach(var r in map.Map.rooms){Vector2 anchor=new Vector2(r.x+4500,r.y+(o?.type=="O002"&&o.state=="active"?12000:4500));string id="explore-"+state+"-"+r.id;
       if(Vector2.Distance(p,anchor)<800)visited.Add(id);if(!visited.Contains(id))targets.Add(Tuple.Create(id,anchor));}
     }
    }
    if(targets.Count>0)goal=targets.OrderBy(t=>Vector2.Distance(p,t.Item2)).First().Item2;
    else {var r=map.Map.rooms[(wander++)%map.Map.rooms.Length];goal=new Vector2(r.x+r.w/2,r.y+r.h/2);}
    path=Route(map,p,goal);replan=Time.realtimeSinceStartup+1;
   }
   Vector2 next=p;for(int i=path.Count-1;i>=0;i--)if(Clear(map,p,path[i])){next=path[i];break;}
   yield return Move(page,Vector2.Distance(p,goal)<650?Vector2.zero:(next-p).normalized);
  }
  yield return Move(page,Vector2.zero);
  if(map.Gameplay.result_preview?.outcome!="victory")throw new Exception("VICTORY ATTEMPT frozen without victory");
  if(storyRun&&!map.Gameplay.self.items.Any(x=>x.kind=="story"))throw new Exception("STORY ATTEMPT no story carried at victory");
  if(huntRun&&(map.Gameplay.self.objective?.type!="O001"||map.Gameplay.self.objective.state!="accepted"))throw new Exception("HUNT ATTEMPT not accepted as O001");
  Debug.Log("VICTORY REALTIME PASS: server froze victory after normal 300-second clock");
 }
}
#endif
