using System;
using System.Collections.Generic;
using UnityEngine;

namespace CivilizationReset
{
    // Generated static map; dynamic positions always come from filtered server snapshots.
    public sealed class RoomMapView
    {
        [Serializable] public sealed class Box {public string id;public float x,y,w,h;}
        [Serializable] public sealed class Point {public string id;public float x,y;}
        [Serializable] public sealed class Link {public string a,b;public float x,y;}
        [Serializable] public sealed class Data {public string map_id,map_version;public float width,height;public Box[] walls,rooms;public Point[] spawns,hiding;public Link[] links;}
        [Serializable] public sealed class Actor {public string actor_id;public float x,y;public long ack;}
        [Serializable] public sealed class Motion {public Actor self;public Actor[] visible;}
        public Data Map {get;private set;}
        public Motion State {get;set;}
        public RoomGameplay.State Gameplay {get;set;}
        public bool FullMap {get;private set;}
        public bool Spectating {get;set;}
        public readonly Dictionary<string,string> Appearances=new Dictionary<string,string>();
        private readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
        public Texture2D Art(string name){Texture2D value;if(!art.TryGetValue(name,out value)){value=Resources.Load<Texture2D>("UI05/"+name);art[name]=value;}return value;}
        public string ActorArt(string id){string value;return id!=null&&Appearances.TryGetValue(id,out value)?value=="appearance_male_01"?"sprite_male":value=="appearance_female_01"?"sprite_female":null:null;}
        private void Picture(Rect rect,string name,Color tint){var texture=name==null?null:Art(name);if(!texture){Fill(rect,tint);return;}var old=GUI.color;GUI.color=tint;GUI.DrawTexture(rect,texture,ScaleMode.ScaleToFit);GUI.color=old;}
        private bool dragging;private Vector2 joystick;
        private static Texture2D patrolCone;
        public RoomMapView(){var asset=Resources.Load<TextAsset>("RoomMap");if(asset)try{Map=JsonUtility.FromJson<Data>(asset.text);}catch{Map=null;}}
        public bool Valid(string version){return Map!=null&&version==Map.map_version&&Map.map_id=="M001"&&Map.width==72000&&Map.height==54000&&Map.rooms!=null&&Map.rooms.Length==12&&Map.links!=null&&Map.links.Length==17&&Map.spawns!=null&&Map.spawns.Length==50&&Map.hiding!=null&&Map.hiding.Length==48&&Map.walls!=null&&Map.walls.Length>0;}
        public Vector2 Direction(bool enabled){
            if(!enabled||FullMap){dragging=false;joystick=Vector2.zero;return Vector2.zero;}
            var keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
                (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
            if(dragging&&!Input.GetMouseButton(0)){dragging=false;joystick=Vector2.zero;}
            return Vector2.ClampMagnitude(dragging?joystick:keys,1);
        }
        private static void Fill(Rect r,Color color){var prior=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prior;}
        public void Draw(Rect viewport,Font font,bool enabled){
            if(Map==null||State==null||State.self==null)return;
            var label=new GUIStyle(GUI.skin.label){font=font,fontSize=viewport.height<420?13:18,normal={textColor=Color.white}};
            Fill(viewport,new Color(.05f,.09f,.14f));
            float worldW=FullMap?Map.width:18000,worldH=FullMap?Map.height:10000;
            float scale=Mathf.Min(viewport.width/worldW,viewport.height/worldH);
            float left=FullMap?0:Mathf.Clamp(State.self.x-worldW/2,0,Map.width-worldW),bottom=FullMap?0:Mathf.Clamp(State.self.y-worldH/2,0,Map.height-worldH);
            GUI.BeginGroup(viewport);
            Func<float,float,Vector2> point=(x,y)=>new Vector2((x-left)*scale+(viewport.width-worldW*scale)/2,viewport.height-(y-bottom)*scale-(viewport.height-worldH*scale)/2);
            foreach(var room in Map.rooms){var p=point(room.x,room.y+room.h);Fill(new Rect(p.x,p.y,room.w*scale,room.h*scale),new Color(.22f,.29f,.34f));var center=point(room.x+room.w/2,room.y+room.h/2);GUI.Label(new Rect(center.x-25,center.y-20,80,40),room.id,label);}
            if(!FullMap){for(float x=Mathf.Floor(left/1000)*1000;x<=left+worldW;x+=1000){var p=point(x,bottom);Fill(new Rect(p.x,0,1,viewport.height),new Color(.65f,.72f,.72f,.13f));}for(float y=Mathf.Floor(bottom/1000)*1000;y<=bottom+worldH;y+=1000){var p=point(left,y);Fill(new Rect(0,p.y,viewport.width,1),new Color(.65f,.72f,.72f,.13f));}}
            foreach(var wall in Map.walls){var p=point(wall.x,wall.y+wall.h);var r=new Rect(p.x,p.y,wall.w*scale,wall.h*scale);Fill(r,new Color(.08f,.15f,.23f));Fill(new Rect(r.x,r.y,r.width,Mathf.Min(3,r.height)),new Color(.72f,.61f,.36f));}
            foreach(var hiding in Map.hiding){var p=point(hiding.x,hiding.y);bool closed=Gameplay!=null&&Array.IndexOf(Gameplay.closed_hides??new string[0],hiding.id)>=0;if(FullMap)Fill(new Rect(p.x-3,p.y-3,6,6),closed?Color.red:Color.green);else Picture(new Rect(p.x-17,p.y-26,34,34),"icon_shield",closed?Color.gray:new Color(.45f,1,.8f));}
            if(!FullMap){
                if(Gameplay!=null){
                    foreach(var node in Gameplay.nodes??new RoomGameplay.Node[0]){var p=point(node.x,node.y);Fill(new Rect(p.x-10,p.y-10,20,20),node.completed?Color.gray:new Color(.2f,.8f,.9f));
                        }
                    foreach(var npc in Gameplay.npcs??new RoomGameplay.Npc[0]){
                        var p=point(npc.x,npc.y);
                        if(npc.state=="telegraph"){
                            if(patrolCone==null){patrolCone=new Texture2D(96,96,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};
                                var pixels=new Color[96*96];float cos=Mathf.Cos(Protocol.RulesGenerated.PatrolAttackAngleDegrees*Mathf.Deg2Rad/2);
                                for(int y=0;y<96;y++)for(int x=0;x<96;x++){float dx=(x-47.5f)/48,dy=(y-47.5f)/48,d=Mathf.Sqrt(dx*dx+dy*dy);pixels[y*96+x]=d<=1&&dx>=d*cos?new Color(1,.2f,.05f,.6f):Color.clear;}
                                patrolCone.SetPixels(pixels);patrolCone.Apply();}
                            var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(-Mathf.Atan2(npc.aim_y,npc.aim_x)*Mathf.Rad2Deg,p);
                            float radius=Protocol.RulesGenerated.PatrolAttackRange*scale;GUI.DrawTexture(new Rect(p.x-radius,p.y-radius,radius*2,radius*2),patrolCone);GUI.matrix=matrix;
                        }
                        float height=2300*scale;Picture(new Rect(p.x-height*.45f,p.y-height,height*.9f,height),"sprite_sentry",Color.white);
                        GUI.Label(new Rect(p.x-45,p.y-height-28,130,28),npc.state=="telegraph"?"危险扇形":npc.state=="recover"?"攻击恢复":"巡逻者",label);
                    }
                    foreach(var footprint in Gameplay.footprints??new RoomGameplay.Point[0]){var p=point(footprint.x,footprint.y);Fill(new Rect(p.x-2,p.y-2,4,4),new Color(.7f,.6f,.3f));}
                    foreach(var item in Gameplay.items??new RoomGameplay.Point[0]){var p=point(item.x,item.y);Picture(new Rect(p.x-18,p.y-30,36,36),item.kind=="health"?"icon_health":item.kind=="memory"?"memory_fragment":item.kind=="box"?"icon_box":"loot_pouch",Color.white);}
                }
                var actors=new List<Actor>(State.visible??new Actor[0]);actors.Add(State.self);actors.Sort((a,b)=>b.y.CompareTo(a.y));
                foreach(var actor in actors){bool ownActor=actor.actor_id==State.self.actor_id;var self=Gameplay==null?null:Gameplay.self;RoomGameplay.Visible status=null;if(Gameplay!=null)status=Array.Find(Gameplay.visible??new RoomGameplay.Visible[0],s=>s.actor_id==actor.actor_id);DrawActor(actor.actor_id,point(actor.x,actor.y),scale,ownActor,ownActor?self!=null&&(!self.alive||self.stone_remaining_ms>0):status!=null&&(!status.alive||status.stone),ownActor?self!=null&&self.pending_attack:status!=null&&status.pending_attack,ownActor&&self!=null&&self.hide_state=="hidden");}
            }
            if(FullMap)DrawActor(State.self.actor_id,point(State.self.x,State.self.y),scale,true,false,false,false);
            if(!FullMap&&Gameplay!=null)foreach(var node in Gameplay.nodes??new RoomGameplay.Node[0]){
                var p=point(node.x,node.y);var text=new Rect(p.x-70,p.y+12,180,28);Fill(text,new Color(.05f,.09f,.14f,.9f));
                GUI.Label(text,node.id+(node.completed?" 已完成":" 公共任务"),label);
            }
            if(Gameplay!=null){
                foreach(var p in Gameplay.submit_points??new RoomGameplay.GoalPoint[0]){var screen=point(p.x,p.y);Fill(new Rect(screen.x-6,screen.y-6,12,12),Color.white);GUI.Label(new Rect(screen.x+8,screen.y,150,26),"提交点 "+p.room,label);}
                foreach(var p in Gameplay.survey_points??new RoomGameplay.GoalPoint[0]){if(p.completed)continue;var screen=point(p.x,p.y);Fill(new Rect(screen.x-5,screen.y-5,10,10),Color.yellow);GUI.Label(new Rect(screen.x+8,screen.y-25,150,26),"调查 "+p.room,label);}
            }
            GUI.EndGroup();
            var button=new GUIStyle(GUI.skin.button){font=font,fontSize=18};
            if(GUI.Button(new Rect(viewport.xMax-150,viewport.y+8,140,40),FullMap?"关闭地图":"地图（M）",button))FullMap=!FullMap;
            GUI.Label(new Rect(viewport.x+10,viewport.y+8,viewport.width-170,50),Spectating?"有限观战 · 仅显示公开视野":FullMap?"自己与静态结构 · 黄点调查 / 白点提交":"WASD / 摇杆移动 · E交互 / 空格攻击",label);
            if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.M){FullMap=!FullMap;Event.current.Use();}
            if(!FullMap&&!Spectating){
                var pad=new Rect(viewport.x+18,viewport.yMax-132,114,114);Picture(pad,"joystick_base",Color.white);
                GUI.Label(new Rect(pad.x+30,pad.y-26,80,26),"移动",label);
                var evt=Event.current;
                if(enabled&&evt.type==EventType.MouseDown&&pad.Contains(evt.mousePosition)){dragging=true;evt.Use();}
                if(dragging){var p=evt.mousePosition-pad.center;joystick=Vector2.ClampMagnitude(new Vector2(p.x,-p.y)/45,1);if(evt.type==EventType.MouseUp){dragging=false;joystick=Vector2.zero;evt.Use();}}
                Picture(new Rect(pad.center.x+joystick.x*40-22,pad.center.y-joystick.y*40-22,44,44),"joystick_knob",Color.white);
            }
        }
        private void DrawActor(string id,Vector2 feet,float scale,bool own,bool stone,bool attacking,bool hidden){
            if(FullMap){Fill(new Rect(feet.x-4,feet.y-4,8,8),Color.yellow);return;}
            float height=1700*scale;
            Picture(new Rect(feet.x-height*.36f,feet.y-height*.12f,height*.72f,height*.24f),"target_ring",own?new Color(1,.85f,.4f):new Color(.5f,.8f,1));
            Picture(new Rect(feet.x-height*.34f,feet.y-height,height*.68f,height),ActorArt(id)??"icon_move",stone?new Color(.5f,.6f,.7f):hidden?new Color(.6f,1,.85f,.4f):Color.white);
            if(stone||attacking)Picture(new Rect(feet.x-14,feet.y-height-30,28,28),stone?"status_petrified":"icon_attack",Color.white);
        }
    }
}
