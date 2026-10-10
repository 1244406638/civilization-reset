using UnityEngine;
namespace CivilizationReset {
    public sealed class MapArt {
        readonly Texture2D texture;readonly BossAnimation.Atlas atlas;
        public MapArt(){texture=CivilizationReset.Content.ContentAssets.Load<Texture2D>("WorldArt/M001-props-v1");var data=CivilizationReset.Content.ContentAssets.Load<TextAsset>("WorldArt/M001-props-v1");if(data)try{atlas=JsonUtility.FromJson<BossAnimation.Atlas>(data.text);}catch{atlas=null;}}
        public bool Draw(int index,Vector2 feet,float height,Rect? self=null){if(!texture||atlas?.frames==null||index<0||index>=atlas.frames.Length)return false;var f=atlas.frames[index];if(f.h<=0)return false;float scale=height/f.h;var rect=new Rect(feet.x-f.pivot_x*scale,feet.y-f.pivot_y*scale,f.w*scale,f.h*scale);var old=GUI.color;if(self.HasValue)GUI.color=new Color(old.r,old.g,old.b,old.a*RoomMapView.OcclusionOpacity(rect,self.Value,feet.y,self.Value.yMax));GUI.DrawTextureWithTexCoords(rect,texture,new Rect(f.x/atlas.width,1-(f.y+f.h)/atlas.height,f.w/atlas.width,f.h/atlas.height),true);GUI.color=old;return true;}
    }
}
