using System;
using System.Collections.Generic;
using UnityEngine;
namespace CivilizationReset
{
    // Snapshot-owned destruction. First receipt/reconnection shows the current state without replay.
    public sealed class DecorationView
    {
        [Serializable] public sealed class Crop {public float x,y,w,h,width,height;}
        private sealed class Door {public bool destroyed;public float changed=-1;}
        private readonly Dictionary<string,Door> doors=new Dictionary<string,Door>();
        private readonly Func<float> clock;private bool active=true;private float paused;
        private Texture2D intact,broken;private Crop intactCrop,brokenCrop;
        public DecorationView(Func<float> time){clock=time;}
        public void SetActive(bool value){if(active&&!value)paused=clock();active=value;}
        public void Receive(RoomGameplay.Decoration[] values){
            var seen=new HashSet<string>();foreach(var d in values??new RoomGameplay.Decoration[0]){if(d==null||string.IsNullOrEmpty(d.id))continue;seen.Add(d.id);Door prior;
                if(!doors.TryGetValue(d.id,out prior)){doors[d.id]=new Door{destroyed=d.destroyed};continue;}
                if(prior.destroyed!=d.destroyed){prior.destroyed=d.destroyed;prior.changed=d.destroyed?clock():-1;}}
            foreach(var id in new List<string>(doors.Keys))if(!seen.Contains(id))doors.Remove(id);
        }
        public float Progress(string id){Door d;if(!doors.TryGetValue(id,out d)||!d.destroyed)return 0;return d.changed<0?1:Mathf.Clamp01(((active?clock():paused)-d.changed)/.25f);}
        private void Load(){if(intact)return;intact=CivilizationReset.Content.ContentAssets.Load<Texture2D>("BossAnimations/door_intact");broken=CivilizationReset.Content.ContentAssets.Load<Texture2D>("BossAnimations/door_broken");TextAsset a=CivilizationReset.Content.ContentAssets.Load<TextAsset>("BossAnimations/door_intact"),b=CivilizationReset.Content.ContentAssets.Load<TextAsset>("BossAnimations/door_broken");if(a)intactCrop=JsonUtility.FromJson<Crop>(a.text);if(b)brokenCrop=JsonUtility.FromJson<Crop>(b.text);}
        private static void Picture(Texture2D texture,Crop crop,Vector2 feet,float width,float alpha){if(!texture||crop==null)return;float height=width*crop.h/crop.w;var old=GUI.color;GUI.color=new Color(old.r,old.g,old.b,old.a*alpha);GUI.DrawTextureWithTexCoords(new Rect(feet.x-width/2,feet.y-height,width,height),texture,new Rect(crop.x/crop.width,1-(crop.y+crop.h)/crop.height,crop.w/crop.width,crop.h/crop.height));GUI.color=old;}
        public void Draw(RoomGameplay.Decoration door,Vector2 feet,float scale,Rect? self=null){Load();var old=GUI.color;if(self.HasValue&&intactCrop!=null){float width=2100*scale,height=width*intactCrop.h/intactCrop.w;GUI.color=new Color(old.r,old.g,old.b,old.a*RoomMapView.OcclusionOpacity(new Rect(feet.x-width/2,feet.y-height,width,height),self.Value,feet.y,self.Value.yMax));}float progress=Progress(door.id);if(!door.destroyed)Picture(intact,intactCrop,feet,2100*scale,1);else{Picture(broken,brokenCrop,feet,2300*scale,1);if(progress<1)Picture(intact,intactCrop,feet,2100*scale,1-progress);}GUI.color=old;}
    }
}
