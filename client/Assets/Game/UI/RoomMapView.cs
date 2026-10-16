using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CivilizationReset
{
    // Generated static map; dynamic positions always come from filtered server snapshots.
    public sealed class RoomMapView
    {
        [Serializable] public sealed class Box {public string id;public float x,y,w,h;}
        [Serializable] public sealed class Point {public string id;public float x,y;}
        [Serializable] public sealed class Link {public string a,b;public float x,y;}
        [Serializable] public sealed class Data {public string map_id,map_version;public float width,height;public Box[] walls,rooms,obstacles;public Point[] spawns,hiding;public Link[] links;}
        private Texture2D obstacleArt;
        [Serializable] public sealed class Actor {public string actor_id;public float x,y;public long ack;}
        [Serializable] public sealed class Motion {public Actor self;public Actor[] visible;}
        public Data Map {get;private set;}
        public string SubmissionGuide(){
            if(Gameplay?.self?.objective?.state!="ready"||State?.self==null||Map?.rooms==null)return null;
            var goals=Gameplay.submit_points;if(goals==null||goals.Length==0)return null;
            var own=State.self;var room=Array.Find(Map.rooms,r=>own.x>=r.x&&own.x<r.x+r.w&&own.y>=r.y&&own.y<r.y+r.h);if(room==null)return null;
            var queue=new Queue<string>();var first=new Dictionary<string,string>();queue.Enqueue(room.id);first[room.id]=room.id;
            while(queue.Count>0){var current=queue.Dequeue();
                if(Array.Exists(goals,g=>g.room==current))return current==room.id?"已到提交房间 · 靠近白色提交点长按3秒":"提交路线：从 "+room.id+" 经门口去 "+first[current]+" → "+current;
                foreach(var link in Map.links??new Link[0]){var next=link.a==current?link.b:link.b==current?link.a:null;if(next==null||first.ContainsKey(next))continue;first[next]=current==room.id?next:first[current];queue.Enqueue(next);}
            }
            return "打开地图查看已公布的提交房间";
        }
        private Motion state;
        private readonly Dictionary<string,Vector2> lastPositions=new Dictionary<string,Vector2>();
        private readonly Dictionary<string,bool> facingLeft=new Dictionary<string,bool>();
        private sealed class DisplayTrack {public Vector2 from,to;public float start,duration;}
        private readonly Dictionary<string,DisplayTrack> display=new Dictionary<string,DisplayTrack>();
        private readonly Func<float> clock;
        private float lastSnapshot=-1;
        private bool smooth=true;
        private readonly BossAnimation bossAnimation;
        private readonly PlayerAnimation playerAnimation;
        private Texture2D floorArt;private Texture2D floorVariants;private readonly MapArt mapArt;
        private readonly DecorationView decorations;
        private readonly MapScenery scenery=new MapScenery();
        private readonly LootArt lootArt=new LootArt();
        public Vector2 DisplayPosition(Actor actor){DisplayTrack track;return actor!=null&&display.TryGetValue(actor.actor_id,out track)?Sample(track,clock()):actor==null?Vector2.zero:new Vector2(actor.x,actor.y);}
        private static Vector2 Sample(DisplayTrack track,float now){return Vector2.Lerp(track.from,track.to,track.duration<=0?1:Mathf.Clamp01((now-track.start)/track.duration));}
        public void SetPresentationActive(bool active){playerAnimation.SetActive(active);bossAnimation.SetActive(active);decorations.SetActive(active);smooth=active;if(!active){foreach(var track in display.Values){track.from=track.to;track.duration=0;}foreach(var track in npcDisplay.Values){track.from=track.to;track.duration=0;}}}
        private bool ClearDisplayPath(Vector2 from,Vector2 to){
            if(Map==null)return false;
            // Conservative visual guard around authoritative walls; never a gameplay collision decision.
            return ClearDisplayBoxes(Map.walls,from,to)&&ClearDisplayBoxes(Map.obstacles,from,to);
        }
        private static bool ClearDisplayBoxes(Box[] boxes,Vector2 from,Vector2 to){
            if(boxes==null)return true;
            foreach(var wall in boxes){float low=0,high=1;var delta=to-from;
                if(Slab(from.x,delta.x,wall.x-280,wall.x+wall.w+280,ref low,ref high)&&Slab(from.y,delta.y,wall.y-280,wall.y+wall.h+280,ref low,ref high))return false;
            }return true;
        }
        private static bool Slab(float origin,float delta,float min,float max,ref float low,ref float high){if(Mathf.Abs(delta)<.001f)return origin>min&&origin<max;float a=(min-origin)/delta,b=(max-origin)/delta;low=Mathf.Max(low,Mathf.Min(a,b));high=Mathf.Min(high,Mathf.Max(a,b));return low<high;}
        public Motion State {get{return state;}set{
            var current=new HashSet<string>();
            float now=clock(),interval=lastSnapshot<0?0:now-lastSnapshot;
            if(value!=null&&value.self!=null){var actors=new List<Actor>(value.visible??new Actor[0]);actors.Add(value.self);
                foreach(var actor in actors){if(actor==null||string.IsNullOrEmpty(actor.actor_id))continue;current.Add(actor.actor_id);Vector2 before;
                    if(lastPositions.TryGetValue(actor.actor_id,out before)&&Mathf.Abs(actor.x-before.x)>.1f)facingLeft[actor.actor_id]=actor.x<before.x;
                    lastPositions[actor.actor_id]=new Vector2(actor.x,actor.y);
                    var target=new Vector2(actor.x,actor.y);DisplayTrack track;
                    if(!display.TryGetValue(actor.actor_id,out track)){track=new DisplayTrack{from=target,to=target};display[actor.actor_id]=track;}
                    else if(track.to!=target){var from=Sample(track,now);bool blend=smooth&&interval>0&&interval<=.35f&&Vector2.Distance(from,target)<=1800&&ClearDisplayPath(from,target);track.from=blend?from:target;track.to=target;track.start=now;track.duration=blend?Mathf.Clamp(interval,.05f,.25f):0;}
                }}
            foreach(var id in new List<string>(lastPositions.Keys))if(!current.Contains(id)){lastPositions.Remove(id);facingLeft.Remove(id);display.Remove(id);}
            state=value;lastSnapshot=value==null?-1:now;
        }}
        public bool FacesLeft(string id){bool value;return id!=null&&facingLeft.TryGetValue(id,out value)&&value;}
        private RoomGameplay.State gameplay;
        private readonly Dictionary<string,RoomGameplay.Node> knownNodes=new Dictionary<string,RoomGameplay.Node>();
        public RoomGameplay.Node[] KnownNodes=>knownNodes.Values.Select(n=>new RoomGameplay.Node{id=n.id,room=n.room,name=n.name,x=n.x,y=n.y,completed=n.completed}).ToArray();
        public string HuntRoom=>!Spectating&&clock()-npcSnapshot<=.35f?gameplay?.self?.hunt_hint?.room:null;
        public static float OcclusionOpacity(Rect prop,Rect actor,float propFoot,float actorFoot){return propFoot>actorFoot&&prop.Overlaps(actor) ? .35f : 1f;}

        private readonly Dictionary<string,DisplayTrack> npcDisplay=new Dictionary<string,DisplayTrack>();private float npcSnapshot=-1;
        private readonly HashSet<string> npcLeft=new HashSet<string>();
        public Vector2 Aim=Vector2.right;
        public Vector2 NpcPosition(RoomGameplay.Npc npc){DisplayTrack track;return !string.IsNullOrEmpty(npc.id)&&npcDisplay.TryGetValue(npc.id,out track)?Sample(track,clock()):new Vector2(npc.x,npc.y);}
        public RoomGameplay.State Gameplay {get{return gameplay;}set{
            float now=clock(),interval=npcSnapshot<0?0:now-npcSnapshot;var current=new HashSet<string>();
            if(value==null||Spectating)knownNodes.Clear();
            foreach(var node in value?.nodes??new RoomGameplay.Node[0])if(node!=null&&!string.IsNullOrEmpty(node.id))knownNodes[node.id]=new RoomGameplay.Node{id=node.id,room=node.room,name=node.name,x=node.x,y=node.y,completed=node.completed};
            foreach(var npc in value?.npcs??new RoomGameplay.Npc[0]){if(npc==null||string.IsNullOrEmpty(npc.id))continue;current.Add(npc.id);var target=new Vector2(npc.x,npc.y);DisplayTrack track;
                if(!npcDisplay.TryGetValue(npc.id,out track)){track=new DisplayTrack{from=target,to=target};npcDisplay[npc.id]=track;}
                float horizontal=npc.state=="telegraph"?npc.aim_x:target.x-track.to.x;if(Mathf.Abs(horizontal)>.01f){if(horizontal<0)npcLeft.Add(npc.id);else npcLeft.Remove(npc.id);}
                var from=Sample(track,now);bool blend=smooth&&(npc.state=="chase"||npc.state=="patrol"||npc.state=="investigate"||npc.state=="charge")&&interval>0&&interval<=.35f&&Vector2.Distance(from,target)<=(npc.kind=="boss"?3000:1800)&&ClearDisplayPath(from,target);
                // Repeated snapshots must not restart an in-flight correction. Non-moving
                // states still snap immediately so locked attacks use the server origin.
                if(!blend||track.to!=target){track.from=blend?from:target;track.to=target;track.start=now;track.duration=blend?Mathf.Clamp(interval,.05f,.25f):0;}
            }
            foreach(var id in new List<string>(npcDisplay.Keys))if(!current.Contains(id)){npcDisplay.Remove(id);npcLeft.Remove(id);}
            if(value?.self!=null&&value.self.pending_attack&&state?.self!=null){DisplayTrack own;if(display.TryGetValue(state.self.actor_id,out own)){own.from=own.to;own.duration=0;}if(Mathf.Abs(value.self.attack_aim_x)>.01f)facingLeft[state.self.actor_id]=value.self.attack_aim_x<0;}
            bossAnimation.Receive(value?.npcs);decorations.Receive(value?.decorative_doors);gameplay=value;playerAnimation.Receive(state,value);npcSnapshot=value==null?-1:now;
        }}
        public static bool InSector(float x,float y,Vector2 direction,float radius,float degrees){float d=Mathf.Sqrt(x*x+y*y);return d<=radius&&(d==0||Vector2.Dot(new Vector2(x,y)/d,direction.normalized)>=Mathf.Cos(degrees*Mathf.Deg2Rad/2));}
        private static readonly Dictionary<string,Texture2D> cones=new Dictionary<string,Texture2D>();
        private static Texture2D Sector(Vector2 direction,float degrees){
            string key=direction.x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+direction.y.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+degrees;
            Texture2D texture;if(cones.TryGetValue(key,out texture))return texture;
            if(cones.Count>=64){foreach(var old in cones.Values)UnityEngine.Object.Destroy(old);cones.Clear();}
            texture=new Texture2D(96,96,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};var pixels=new Color[96*96];
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){
                var p=new Vector2((x-47.5f)/48,(y-47.5f)/48);
                if(!InSector(p.x,p.y,direction,1,degrees))continue;
                // A contrasting inner rim remains readable on pale floors. Keep every
                // coloured pixel inside the authoritative radius and angular boundary.
                bool edge=p.magnitude>=.94f;
                if(degrees<359)edge|=Vector2.Angle(p,direction)>=degrees/2-3;
                pixels[y*96+x]=edge?new Color(1,.55f,.12f,.95f):new Color(1,.2f,.05f,.5f);
            }
            texture.SetPixels(pixels);texture.Apply();cones[key]=texture;return texture;
        }
        private static Texture2D ChargeBand(Vector2 direction,float ratio){
            string key="charge:"+direction.x+":"+direction.y+":"+ratio;Texture2D texture;if(cones.TryGetValue(key,out texture))return texture;
            if(cones.Count>=64){foreach(var old in cones.Values)UnityEngine.Object.Destroy(old);cones.Clear();}
            texture=new Texture2D(96,96,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};var pixels=new Color[96*96];var aim=direction.normalized;
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){var p=new Vector2((x-47.5f)/48,(y-47.5f)/48);float along=Vector2.Dot(p,aim),side=Mathf.Abs(p.x*aim.y-p.y*aim.x);pixels[y*96+x]=along>=0&&along<=1&&side<=ratio/2?new Color(1,.2f,.05f,.45f):Color.clear;}
            texture.SetPixels(pixels);texture.Apply();cones[key]=texture;return texture;
        }
        public bool FullMap {get;private set;}
        public bool Spectating {get;set;}
        public readonly HashSet<string> Bots=new HashSet<string>();
        public readonly Dictionary<string,string> Outfits=new Dictionary<string,string>();
        public readonly Dictionary<string,string> Appearances=new Dictionary<string,string>();
        private readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
        public Texture2D Art(string name){Texture2D value;if(!art.TryGetValue(name,out value)){value=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI05/"+name);art[name]=value;}return value;}
        public string ActorArt(string id){string value;return id!=null&&Appearances.TryGetValue(id,out value)?value=="appearance_male_01"?"sprite_male":value=="appearance_female_01"?"sprite_female":null:null;}
        private void Picture(Rect rect,string name,Color tint,bool flip=false){var texture=name==null?null:Art(name);if(!texture){Fill(rect,tint);return;}var old=GUI.color;GUI.color=tint;
            float fit=Mathf.Min(rect.width/texture.width,rect.height/texture.height);var image=new Rect(rect.center.x-texture.width*fit/2,rect.center.y-texture.height*fit/2,texture.width*fit,texture.height*fit);
            GUI.DrawTextureWithTexCoords(image,texture,flip?new Rect(1,0,-1,1):new Rect(0,0,1,1));GUI.color=old;}
        private void Highlight(Vector2 p,string id){if(string.IsNullOrEmpty(id)||Spectating||FullMap||Gameplay==null||Gameplay.self==null||Gameplay.self.context==null||Gameplay.self.context.id!=id)return;Picture(new Rect(p.x-30,p.y-14,60,28),"target_ring",new Color(1,.85f,.3f));}
        private bool dragging;private Vector2 joystick;

        public RoomMapView(Func<float> time=null){clock=time??(()=>Time.realtimeSinceStartup);bossAnimation=new BossAnimation(clock);playerAnimation=new PlayerAnimation(clock);floorArt=CivilizationReset.Content.ContentAssets.Load<Texture2D>("WorldArt/M001-floor-v1");mapArt=new MapArt();decorations=new DecorationView(clock);var asset=CivilizationReset.Content.ContentAssets.Load<TextAsset>("RoomMap");if(asset)try{Map=JsonUtility.FromJson<Data>(asset.text);}catch{Map=null;}}
        public bool Valid(string version){return Map!=null&&version==Map.map_version&&Map.map_id=="M001"&&Map.width==72000&&Map.height==54000&&Map.rooms!=null&&Map.rooms.Length==12&&Map.links!=null&&Map.links.Length==17&&Map.spawns!=null&&Map.spawns.Length==50&&Map.hiding!=null&&Map.hiding.Length==48&&Map.walls!=null&&Map.walls.Length>0;}
        private bool leftLayout;
        private void CheckControlLayout(){if(leftLayout==SettingsRuntime.LeftHanded)return;leftLayout=SettingsRuntime.LeftHanded;dragging=false;joystick=Vector2.zero;}
        public Vector2 Direction(bool enabled){CheckControlLayout();
            if(!enabled||FullMap){dragging=false;joystick=Vector2.zero;return Vector2.zero;}
            var keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
                (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
            if(dragging&&!Input.GetMouseButton(0)){dragging=false;joystick=Vector2.zero;}
            return Vector2.ClampMagnitude(dragging?joystick:keys,1);
        }
        private static void MapTag(Vector2 center,string text,GUIStyle source){
            var style=new GUIStyle(source){fontSize=source.fontSize<=16?12:14,alignment=TextAnchor.MiddleCenter,wordWrap=false,padding=new RectOffset(7,7,2,2),normal={textColor=new Color(.08f,.21f,.32f)}};
            float width=style.CalcSize(new GUIContent(text)).x;var rect=new Rect(center.x-width/2,center.y-12,width,24);
            Fill(rect,new Color(.74f,.62f,.37f));Fill(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),new Color(.94f,.97f,1,.97f));GUI.Label(rect,text,style);
        }
        private static void ShadowLabel(Rect r,string text,GUIStyle style){var previous=style.normal.textColor;style.normal.textColor=new Color(.02f,.04f,.08f,.95f);GUI.Label(new Rect(r.x+1,r.y+1,r.width,r.height),text,style);style.normal.textColor=previous;GUI.Label(r,text,style);}
        private static void Fill(Rect r,Color color){var prior=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prior;}
        public static string LootCaption(RoomGameplay.Point item){switch(item.kind){case "memory":return "记忆碎片 +"+item.amount;case "health":return "生命包";case "relic":return RoomGameplay.ItemName(item.kind,item.variant);case "box":return "目标盲盒";case "story":return "故事收藏物";default:return "地面物品";}}
        public void Draw(Rect viewport,Font font,bool enabled){
            if(Map==null||State==null||State.self==null)return;
            var label=new GUIStyle(GUI.skin.label){font=font,fontSize=viewport.height<420?16:18,normal={textColor=Color.white}};
            Fill(viewport,new Color(.05f,.09f,.14f));
            float worldW=FullMap?Map.width:18000,worldH=FullMap?Map.height:10000;
            float scale=Mathf.Min(viewport.width/worldW,viewport.height/worldH);
            var camera=DisplayPosition(State.self);
            float left=FullMap?0:Mathf.Clamp(camera.x-worldW/2,0,Map.width-worldW),bottom=FullMap?0:Mathf.Clamp(camera.y-worldH/2,0,Map.height-worldH);
            GUI.BeginGroup(viewport);
            var layers=new List<KeyValuePair<float,Action>>();
            Func<float,float,Vector2> point=(x,y)=>new Vector2((x-left)*scale+(viewport.width-worldW*scale)/2,viewport.height-(y-bottom)*scale-(viewport.height-worldH*scale)/2);
            foreach(var room in Map.rooms){var p=point(room.x,room.y+room.h);var rect=new Rect(p.x,p.y,room.w*scale,room.h*scale);
                if(!rect.Overlaps(new Rect(0,0,viewport.width,viewport.height)))continue;
                if(!floorVariants)floorVariants=CivilizationReset.Content.ContentAssets.Load<Texture2D>("WorldArt/M001-floor-v2");
                if(FullMap)Fill(rect,new Color(.85f,.91f,.94f));
                else if(scenery.Floor(rect,room,floorVariants)){}
                else if(floorVariants&&!FullMap){int variant=string.IsNullOrEmpty(room.id)?0:(room.id[0]-'A')%4;float split=578f/1254f;var uv=new Rect(variant%2*.5f,variant<2?1-split:0,.5f,variant<2?split:1-split);GUI.DrawTextureWithTexCoords(rect,floorVariants,uv);}
                else if(floorArt){GUI.DrawTexture(rect,floorArt,ScaleMode.StretchToFill);}else Fill(rect,new Color(.22f,.29f,.34f));
                if(FullMap){var center=point(room.x+room.w/2,room.y+room.h*.85f);MapTag(center,room.id+" 房间",label);}
            }
            foreach(var wall in Map.walls){var p=point(wall.x,wall.y+wall.h);var r=new Rect(p.x,p.y,wall.w*scale,wall.h*scale);if(!r.Overlaps(new Rect(0,0,viewport.width,viewport.height)))continue;if(!FullMap)MapScenery.Wall(r,scale);else {Fill(r,new Color(.08f,.15f,.23f));Fill(new Rect(r.x,r.y,r.width,Mathf.Min(3,r.height)),new Color(.72f,.61f,.36f));}}
            var ownFeet=point(camera.x,camera.y);var ownBody=new Rect(ownFeet.x-578*scale,ownFeet.y-1700*scale,1156*scale,1700*scale);
            if(!FullMap){
                if(!obstacleArt)obstacleArt=Content.ContentAssets.Load<Texture2D>("UI05/training_display_tall_v1");
                foreach(var obstacle in Map.obstacles??new Box[0]){
                    var p=point(obstacle.x,obstacle.y+obstacle.h);
                    var rect=new Rect(p.x,p.y,obstacle.w*scale,obstacle.h*scale);
                    scenery.ExhibitBase(rect);
                    // Exact authoritative footprint; keep the wall fallback if art is absent.
                    layers.Add(new KeyValuePair<float,Action>(obstacle.y,()=>{
                        int variant=Mathf.FloorToInt(obstacle.x/18000)+Mathf.FloorToInt(obstacle.y/18000)*4+(obstacle.x%18000>9000?1:0);
                        if(scenery.Exhibit(rect,variant,Spectating?(Rect?)null:ownBody))return;
                        if(!obstacleArt)return;
                        var old=GUI.color;
                        if(!Spectating)GUI.color=new Color(old.r,old.g,old.b,old.a*OcclusionOpacity(rect,ownBody,rect.yMax,ownBody.yMax));
                        GUI.DrawTextureWithTexCoords(rect,obstacleArt,new Rect(286f/obstacleArt.width,109f/obstacleArt.height,503f/obstacleArt.width,1264f/obstacleArt.height),true);
                        GUI.color=old;
                    }));
                }
            }
            foreach(var hiding in Map.hiding){var p=point(hiding.x,hiding.y);bool closed=Gameplay!=null&&Array.IndexOf(Gameplay.closed_hides??new string[0],hiding.id)>=0;if(FullMap)Fill(new Rect(p.x-3,p.y-3,6,6),closed?Color.red:Color.green);else{Highlight(p,hiding.id);layers.Add(new KeyValuePair<float,Action>(hiding.y,()=>{if(!mapArt.Draw(closed?1:0,p,1600*scale,Spectating?(Rect?)null:ownBody))Picture(new Rect(p.x-17,p.y-26,34,34),"icon_shield",closed?Color.gray:new Color(.45f,1,.8f));}));}}
            if(!FullMap){
                if(Gameplay!=null){
                    foreach(var door in Gameplay.decorative_doors??new RoomGameplay.Decoration[0]){var mark=point(door.x,door.y);layers.Add(new KeyValuePair<float,Action>(door.y,()=>decorations.Draw(door,mark,scale,Spectating?(Rect?)null:ownBody)));}
                    foreach(var node in Gameplay.nodes??new RoomGameplay.Node[0]){var p=point(node.x,node.y);Highlight(p,node.id);layers.Add(new KeyValuePair<float,Action>(node.y,()=>{if(!mapArt.Draw(node.completed?3:2,p,900*scale))Picture(new Rect(p.x-22,p.y-38,44,44),"icon_hand",node.completed?Color.gray:new Color(.4f,.9f,1));}));
                        }
                    foreach(var npc in Gameplay.npcs??new RoomGameplay.Npc[0]){
                        var position=NpcPosition(npc);var p=point(position.x,position.y);
                        if(npc.state=="telegraph"){
                            // Texture coordinates are world +Y up. No GUI matrix rotation around a group-relative pivot.
                            float radius=(npc.kind=="boss"?npc.range:Protocol.RulesGenerated.PatrolAttackRange)*scale;
                            GUI.DrawTexture(new Rect(p.x-radius,p.y-radius,radius*2,radius*2),Sector(new Vector2(npc.aim_x,npc.aim_y),npc.kind=="boss"?npc.angle:Protocol.RulesGenerated.PatrolAttackAngleDegrees));
                        }
                        if(npc.kind=="boss"&&(npc.state=="charge_warning"||npc.state=="charge")){
                            float range=npc.range*scale;var origin=point(npc.x,npc.y);GUI.DrawTexture(new Rect(origin.x-range,origin.y-range,range*2,range*2),ChargeBand(new Vector2(npc.aim_x,npc.aim_y),npc.width/Mathf.Max(1,npc.range)));
                        }
                        if(npc.kind=="boss"&&(npc.state=="search"||npc.state=="break")){var mark=point(npc.marker_x,npc.marker_y);Picture(new Rect(mark.x-30,mark.y-30,60,60),"target_ring",new Color(1,.25f,.1f));ShadowLabel(new Rect(mark.x-70,mark.y-65,160,32),npc.state=="search"?"藏匿点搜查":"装饰门破坏",label);}
                        layers.Add(new KeyValuePair<float,Action>(position.y,()=>{
                        float height=(npc.kind=="boss"?2900:2300)*scale;if(!bossAnimation.Draw(npc,p,height))Picture(new Rect(p.x-height*.45f,p.y-height,height*.9f,height),"sprite_sentry",npc.kind=="boss"?new Color(1,.75f,.5f):Color.white,npc.id!=null&&npcLeft.Contains(npc.id));
                        string caption=npc.kind=="boss"?(npc.boss_id=="B001"?"裂面陶卫":npc.boss_id=="B002"?"空面馆员":"青铜奔兽")+" · 开发动画":"巡逻者";
                        ShadowLabel(new Rect(p.x-90,npc.kind=="boss"?Mathf.Clamp(p.y+4,44,viewport.height-28):Mathf.Max(44,p.y-height-28),240,28),npc.state=="telegraph"?"危险扇形":npc.state=="enter"?"Boss入场预警":caption,label);
                        }));
                    }
                    foreach(var footprint in Gameplay.footprints??new RoomGameplay.Point[0]){var p=point(footprint.x,footprint.y);Fill(new Rect(p.x-2,p.y-2,4,4),new Color(.7f,.6f,.3f));}
                    foreach(var item in Gameplay.items??new RoomGameplay.Point[0]){var p=point(item.x,item.y);Highlight(p,item.id);float size=viewport.height<420?48:58;Picture(new Rect(p.x-size/2,p.y-12,size,24),"target_ring",item.kind=="story"?new Color(.85f,.55f,1,.95f):new Color(.4f,.85f,1,.95f));var icon=new Rect(p.x-size/2,p.y-size-4,size,size);if(!lootArt.Draw(item,icon))Picture(icon,item.kind=="health"?"icon_health":item.kind=="memory"?"memory_fragment":item.kind=="box"?"icon_box":"loot_pouch",Color.white);}
                }
                if(!Spectating&&Gameplay?.self!=null&&Gameplay.self.alive&&Gameplay.self.role=="pursuer"){
                    var origin=Gameplay.self.pending_attack?new Vector2(State.self.x,State.self.y):DisplayPosition(State.self);var feet=point(origin.x,origin.y);float radius=Protocol.RulesGenerated.AttackRange*scale;
                    var direction=Gameplay.self.pending_attack?new Vector2(Gameplay.self.attack_aim_x,Gameplay.self.attack_aim_y):Aim;
                    var old=GUI.color;GUI.color=new Color(1,1,1,Gameplay.self.pending_attack?1:.3f);GUI.DrawTexture(new Rect(feet.x-radius,feet.y-radius,radius*2,radius*2),Sector(direction,Protocol.RulesGenerated.AttackAngleDegrees));GUI.color=old;
                }
                var actors=new List<Actor>(State.visible??new Actor[0]);actors.Add(State.self);actors.Sort((a,b)=>b.y.CompareTo(a.y));
                foreach(var actor in actors){bool ownActor=actor.actor_id==State.self.actor_id;var self=Gameplay==null?null:Gameplay.self;RoomGameplay.Visible status=null;if(Gameplay!=null)status=Array.Find(Gameplay.visible??new RoomGameplay.Visible[0],s=>s.actor_id==actor.actor_id);layers.Add(new KeyValuePair<float,Action>(DisplayPosition(actor).y,()=>DrawActor(actor.actor_id,point(DisplayPosition(actor).x,DisplayPosition(actor).y),scale,ownActor,ownActor?self!=null&&(!self.alive||self.stone_remaining_ms>0):status!=null&&(!status.alive||status.stone),ownActor?self!=null&&self.pending_attack:status!=null&&status.pending_attack,ownActor&&self!=null&&self.hide_state=="hidden")));}
            }
            if(!FullMap&&Gameplay!=null){
                foreach(var p in Gameplay.submit_points??new RoomGameplay.GoalPoint[0]){var screen=point(p.x,p.y);layers.Add(new KeyValuePair<float,Action>(p.y,()=>mapArt.Draw(4,screen,1000*scale)));}
                foreach(var p in Gameplay.survey_points??new RoomGameplay.GoalPoint[0]){if(p.completed)continue;var screen=point(p.x,p.y);layers.Add(new KeyValuePair<float,Action>(p.y,()=>mapArt.Draw(5,screen,900*scale)));}
            }
            foreach(var layer in layers.OrderByDescending(item=>item.Key))layer.Value();
            if(!FullMap&&Gameplay!=null){
                var captions=new List<Rect>();string selected=Gameplay.self?.context?.id;
                var lootLabel=new GUIStyle(label){fontSize=viewport.height<420?13:15,alignment=TextAnchor.MiddleCenter,wordWrap=false,padding=new RectOffset(7,7,2,2),normal={textColor=new Color(.08f,.21f,.32f)}};
                foreach(var item in (Gameplay.items??new RoomGameplay.Point[0]).OrderByDescending(i=>i.id==selected).ThenBy(i=>(new Vector2(i.x,i.y)-camera).sqrMagnitude).ThenBy(i=>i.id,StringComparer.Ordinal)){
                    var p=point(item.x,item.y);string text=LootCaption(item);float width=Mathf.Ceil(lootLabel.CalcSize(new GUIContent(text)).x);
                    var caption=new Rect(p.x-width/2,p.y+12,width,lootLabel.fontSize+10);
                    var clearance=new Rect(caption.x-3,caption.y-3,caption.width+6,caption.height+6);
                    if(caption.xMin<2||caption.xMax>viewport.width-2||caption.yMin<0||caption.yMax>viewport.height||captions.Any(c=>c.Overlaps(clearance)))continue;
                    captions.Add(clearance);
                    Fill(new Rect(caption.x,caption.y+2,caption.width,caption.height),new Color(.04f,.12f,.2f,.25f));
                    Fill(caption,item.id==selected?new Color(.85f,.68f,.31f):new Color(.57f,.65f,.69f,.9f));
                    Fill(new Rect(caption.x+1,caption.y+1,caption.width-2,caption.height-2),new Color(.93f,.97f,1,.96f));
                    Fill(new Rect(caption.center.x-8,caption.y,16,1),new Color(.85f,.68f,.31f));
                    GUI.Label(caption,text,lootLabel);
                }
            }
            if(FullMap){
                foreach(var node in KnownNodes){var p=point(node.x,node.y);Fill(new Rect(p.x-4,p.y-4,8,8),node.completed?Color.gray:Color.cyan);MapTag(new Vector2(p.x,p.y+16),node.completed?"公共任务已完成":"公共任务",label);}
                var hunt=Array.Find(Map.rooms,r=>r.id==HuntRoom);
                if(hunt!=null){var p=point(hunt.x,hunt.y+hunt.h);Fill(new Rect(p.x,p.y,hunt.w*scale,hunt.h*scale),new Color(1,.35f,.1f,.18f));MapTag(new Vector2(p.x+hunt.w*scale/2,p.y+hunt.h*scale*.4f),"追猎线索 · "+hunt.id,label);}
            }
            if(FullMap)DrawActor(State.self.actor_id,point(State.self.x,State.self.y),scale,true,false,false,false);
            if(!FullMap&&Gameplay!=null)foreach(var node in Gameplay.nodes??new RoomGameplay.Node[0]){
                var p=point(node.x,node.y);MapTag(new Vector2(p.x,p.y+28),node.completed?"公共任务已完成":"公共任务 · 长按2秒",label);
            }
            if(Gameplay!=null){
                foreach(var p in Gameplay.submit_points??new RoomGameplay.GoalPoint[0]){var screen=point(p.x,p.y);Fill(new Rect(screen.x-6,screen.y-6,12,12),Color.white);MapTag(new Vector2(screen.x,screen.y+28),"提交目标 · "+p.room,label);}
                foreach(var p in Gameplay.survey_points??new RoomGameplay.GoalPoint[0]){if(p.completed)continue;var screen=point(p.x,p.y);Fill(new Rect(screen.x-5,screen.y-5,10,10),Color.yellow);MapTag(new Vector2(screen.x,screen.y-26),"调查 · "+p.room,label);}
            }

            GUI.EndGroup();
            var button=new GUIStyle(GUI.skin.button){font=font,fontSize=18,normal={background=Art("btn_secondary_normal"),textColor=new Color(.06f,.2f,.34f)},hover={background=Art("btn_secondary_normal"),textColor=new Color(.06f,.2f,.34f)},active={background=Art("btn_secondary_pressed"),textColor=new Color(.06f,.2f,.34f)}};
            if(GUI.Button(new Rect(viewport.xMax-150,viewport.y+8,140,44),FullMap?"关闭地图":"地图（M）",button))FullMap=!FullMap;
            ShadowLabel(FullMap?new Rect(viewport.x+10,viewport.yMax-45,viewport.width-20,40):new Rect(viewport.x+10,viewport.y+8,viewport.width-170,50),Spectating?"有限观战 · 仅显示公开视野":FullMap?"地图：黄色调查 · 白色提交 · 沿门口通行":"WASD / 摇杆移动 · E交互 / 空格攻击",label);
            if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.M){FullMap=!FullMap;Event.current.Use();}
            if(!FullMap&&!Spectating){
                CheckControlLayout();var pad=new Rect(viewport.x+18,viewport.yMax-132,114,114);if(SettingsRuntime.LeftHanded)pad.x=viewport.xMax-132;Picture(pad,"joystick_base",Color.white);
                ShadowLabel(new Rect(pad.x+30,pad.y-26,80,26),"移动",label);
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
            var tint=stone?new Color(.5f,.6f,.7f):hidden?new Color(.6f,1,.85f,.4f):Color.white;
            if(!playerAnimation.Draw(id,ActorArt(id),feet,height,FacesLeft(id),tint,Outfits.ContainsKey(id)?Outfits[id]:null))Picture(new Rect(feet.x-height*.34f,feet.y-height,height*.68f,height),ActorArt(id)??"icon_move",stone?new Color(.5f,.6f,.7f):hidden?new Color(.6f,1,.85f,.4f):Color.white,FacesLeft(id));
            int health=-1;if(Gameplay!=null){var other=Array.Find(Gameplay.visible??new RoomGameplay.Visible[0],s=>s.actor_id==id);health=own&&Gameplay.self!=null?Gameplay.self.health:other!=null?other.health:-1;}
            if(health>=0){float bar=Mathf.Clamp(height*.6f,26,54);Fill(new Rect(feet.x-bar/2-1,feet.y-height-10,bar+2,6),new Color(.03f,.06f,.1f));Fill(new Rect(feet.x-bar/2,feet.y-height-9,bar*Mathf.Clamp01(health/3f),4),own?new Color(.4f,.9f,.6f):new Color(.45f,.75f,1));}
            if(Bots.Contains(id))ShadowLabel(new Rect(feet.x-32,feet.y-height-32,70,24),"机器人",new GUIStyle(GUI.skin.label){font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese"),fontSize=12,normal={textColor=Color.cyan}});
            if(stone||attacking)Picture(new Rect(feet.x-12,feet.y-height-38,24,24),stone?"status_petrified":"icon_attack",Color.white);
        }
    }
}
