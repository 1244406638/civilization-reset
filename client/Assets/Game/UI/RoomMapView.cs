using System;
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
        public bool FullMap {get;private set;}
        private bool dragging;private Vector2 joystick;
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
            var label=new GUIStyle(GUI.skin.label){font=font,fontSize=18,normal={textColor=Color.white}};
            Fill(viewport,new Color(.05f,.09f,.14f));
            float worldW=FullMap?Map.width:18000,worldH=FullMap?Map.height:10000;
            float scale=Mathf.Min(viewport.width/worldW,viewport.height/worldH);
            float left=FullMap?0:Mathf.Clamp(State.self.x-worldW/2,0,Map.width-worldW),bottom=FullMap?0:Mathf.Clamp(State.self.y-worldH/2,0,Map.height-worldH);
            GUI.BeginGroup(viewport);
            Func<float,float,Vector2> point=(x,y)=>new Vector2((x-left)*scale+(viewport.width-worldW*scale)/2,viewport.height-(y-bottom)*scale-(viewport.height-worldH*scale)/2);
            foreach(var room in Map.rooms){var p=point(room.x+room.w/2,room.y+room.h/2);GUI.Label(new Rect(p.x-25,p.y-20,80,40),room.id,label);}
            foreach(var wall in Map.walls){var p=point(wall.x,wall.y+wall.h);Fill(new Rect(p.x,p.y,wall.w*scale,wall.h*scale),new Color(.36f,.46f,.58f));}
            foreach(var hiding in Map.hiding){var p=point(hiding.x,hiding.y);Fill(new Rect(p.x-3,p.y-3,6,6),new Color(.2f,.6f,.45f));}
            if(!FullMap)foreach(var actor in State.visible??new Actor[0])DrawActor(point(actor.x,actor.y),scale,false);
            DrawActor(point(State.self.x,State.self.y),scale,true);
            GUI.EndGroup();
            var button=new GUIStyle(GUI.skin.button){font=font,fontSize=18};
            if(GUI.Button(new Rect(viewport.xMax-150,viewport.y+8,140,40),FullMap?"关闭地图":"地图（M）",button))FullMap=!FullMap;
            GUI.Label(new Rect(viewport.x+10,viewport.y+8,viewport.width-170,50),FullMap?"仅显示自己与静态结构 · 绿色为藏匿点位（交互待接）":"WASD / 方向键 / 左下摇杆 · 服务器权威位置",label);
            if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.M){FullMap=!FullMap;Event.current.Use();}
            if(!FullMap){
                var pad=new Rect(viewport.x+18,viewport.yMax-132,114,114);Fill(pad,new Color(.14f,.22f,.31f,.9f));
                GUI.Label(new Rect(pad.x+30,pad.y+40,80,30),"移动",label);
                var evt=Event.current;
                if(enabled&&evt.type==EventType.MouseDown&&pad.Contains(evt.mousePosition)){dragging=true;evt.Use();}
                if(dragging){var p=evt.mousePosition-pad.center;joystick=Vector2.ClampMagnitude(new Vector2(p.x,-p.y)/45,1);if(evt.type==EventType.MouseUp){dragging=false;joystick=Vector2.zero;evt.Use();}}
                Fill(new Rect(pad.center.x+joystick.x*40-8,pad.center.y-joystick.y*40-8,16,16),Color.white);
            }
        }
        private void DrawActor(Vector2 feet,float scale,bool own){
            if(FullMap){Fill(new Rect(feet.x-4,feet.y-4,8,8),Color.yellow);return;}
            Fill(new Rect(feet.x-280*scale,feet.y-1700*scale,560*scale,1700*scale),own?new Color(1,.8f,.25f):new Color(.45f,.7f,1));
            Fill(new Rect(feet.x-280*scale,feet.y-70*scale,560*scale,140*scale),Color.white);
        }
    }
}
