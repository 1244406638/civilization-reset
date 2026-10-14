using System;
using System.Collections.Generic;
using UnityEngine;

namespace CivilizationReset
{
    // Presentation only. No movement, collision, damage or skill timing is authored here.
    public sealed class BossAnimation
    {
        [Serializable] public sealed class Frame { public float x,y,w,h,pivot_x,pivot_y; public bool faces_right; }
        [Serializable] public sealed class Atlas { public float width,height,reference_height; public Frame[] frames; }
        public struct Pose { public int frame; public bool flip; }
        private sealed class Track { public string state,previous; public float started,received,remaining,x,y; public bool moving,left=true; }
        private readonly Dictionary<string,Track> tracks=new Dictionary<string,Track>();
        private readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        private readonly Dictionary<string,Atlas> atlases=new Dictionary<string,Atlas>();
        private readonly Func<float> clock;
        private bool active=true; private float paused;
        private readonly Dictionary<string,Pose> held=new Dictionary<string,Pose>();
        public BossAnimation(Func<float> time){clock=time;}
        public void SetActive(bool value){
            if(active&&!value){paused=clock();held.Clear();foreach(var id in tracks.Keys)held[id]=Sample(new RoomGameplay.Npc{id=id});}
            if(value)held.Clear();active=value;
        }
        public void Receive(RoomGameplay.Npc[] npcs){
            var seen=new HashSet<string>();float now=clock();
            foreach(var n in npcs??new RoomGameplay.Npc[0]){
                if(n==null||(n.kind!="boss"&&n.kind!="patrol")||string.IsNullOrEmpty(n.id))continue;
                seen.Add(n.id);Track t;
                if(!tracks.TryGetValue(n.id,out t)){t=new Track{state=n.state,started=now,x=n.x,y=n.y};tracks[n.id]=t;}
                if(t.state!=n.state){t.previous=t.state;t.state=n.state;t.started=now;}
                t.moving=Mathf.Abs(n.x-t.x)+Mathf.Abs(n.y-t.y)>.1f;
                // Aim also covers charge warnings and stationary strikes, not just walk direction.
                float facing=(n.state=="telegraph"||n.state=="charge_warning"||n.state=="charge"||n.state=="search"||n.state=="break")?n.aim_x:n.x-t.x;
                if(Mathf.Abs(facing)>.01f)t.left=facing<0;
                t.x=n.x;t.y=n.y;t.remaining=n.telegraph_remaining_ms;t.received=now;
            }
            foreach(var id in new List<string>(tracks.Keys))if(!seen.Contains(id)){tracks.Remove(id);held.Remove(id);}
        }
        public Pose Sample(RoomGameplay.Npc n){
            Track t;if(n==null||string.IsNullOrEmpty(n.id)||!tracks.TryGetValue(n.id,out t))return new Pose();
            Pose frozen;if(!active&&held.TryGetValue(n.id,out frozen))return frozen;
            float now=Mathf.Min(active?clock():paused,t.received+.25f),elapsed=Mathf.Max(0,now-t.started);
            int frame=0;
            switch(t.state){
                case "patrol": case "investigate": case "chase": frame=t.moving?2+(int)(elapsed*6)%2:(int)(elapsed*2)%2;break;
                case "enter": case "retarget": frame=(int)(elapsed*2)%2;break;
                case "telegraph": frame=4;break; // Never show a hit before the authoritative transition.
                case "charge_warning": case "search": case "break": frame=6;break;
                case "charge": frame=(int)(elapsed*10)%2==0?7:3;break;
                case "recover":
                    frame=elapsed<.25f?(t.previous=="telegraph"?5:t.previous=="search"||t.previous=="break"?7:0):0;break;
            }
            return new Pose{frame=frame,flip=!t.left}; // Atlas artwork is left-facing.
        }
        public Atlas Load(string boss){
            if(boss!="B001"&&boss!="B002"&&boss!="B003"&&boss!="P001"&&boss!="M001"&&boss!="F001")return null;
            Atlas atlas;if(atlases.TryGetValue(boss,out atlas))return atlas;
            var folder=(boss=="M001"||boss=="F001")?"PlayerAnimations/":"BossAnimations/";var data=CivilizationReset.Content.ContentAssets.Load<TextAsset>(folder+boss);var tex=CivilizationReset.Content.ContentAssets.Load<Texture2D>(folder+boss);
            if(!data||!tex)return null;
            try {atlas=JsonUtility.FromJson<Atlas>(data.text);}catch{return null;}
            if(atlas?.frames==null||atlas.frames.Length!=8||atlas.reference_height<=0)return null;
            foreach(var f in atlas.frames)if(f.w<=0||f.h<=0||f.x<0||f.y<0||f.x+f.w>atlas.width||f.y+f.h>atlas.height)return null;
            atlases[boss]=atlas;textures[boss]=tex;return atlas;
        }
        public bool Draw(RoomGameplay.Npc npc,Vector2 feet,float height){
            var key=npc.kind=="patrol"?"P001":npc.boss_id;var atlas=Load(key);if(atlas==null)return false;
            var pose=Sample(npc);DrawFrame(key,pose.frame,pose.flip,feet,height);return true;
        }
        public void DrawFrame(string boss,int index,bool flip,Vector2 feet,float height,bool stone=false){
            var a=Load(boss);if(a==null)return;var f=a.frames[Mathf.Clamp(index,0,7)];float scale=height/a.reference_height;
            if(boss=="M001"||boss=="F001")feet+=CosmeticArt.BodyOffset(boss=="M001",index,flip)*height;
            flip=flip^f.faces_right;
            float pivot=flip?f.w-f.pivot_x:f.pivot_x;
            var rect=new Rect(feet.x-pivot*scale,feet.y-f.pivot_y*scale,f.w*scale,f.h*scale);
            var uv=new Rect(f.x/a.width,1-(f.y+f.h)/a.height,f.w/a.width,f.h/a.height);
            if(flip){uv.x+=uv.width;uv.width=-uv.width;}
            GUI.DrawTextureWithTexCoords(rect,stone?StoneTexture.Get(textures[boss]):textures[boss],uv,true);
        }
    }
}
