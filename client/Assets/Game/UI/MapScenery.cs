using UnityEngine;
namespace CivilizationReset {
    // Visual treatment of existing authoritative geometry only.
    public sealed class MapScenery {
        readonly Texture2D tiles,exhibits;
        static readonly Rect[] crops={new Rect(65,35,520,580),new Rect(690,40,505,575),new Rect(65,750,540,450),new Rect(690,625,505,575)};
        public MapScenery(){
            tiles=OptionalTexture("WorldArt/M001-stone-tiles-v3");
            exhibits=OptionalTexture("WorldArt/M001-exhibits-v3");
            if(tiles)tiles.wrapMode=TextureWrapMode.Repeat;
        }
        internal static Texture2D OptionalTexture(string path){
            try{return Content.ContentAssets.Load<Texture2D>(path);}
            catch(System.IO.InvalidDataException error) when(error.Message.StartsWith("CONTENT_ASSET_NOT_READY:",System.StringComparison.Ordinal)){return null;}
        }
        static void Fill(Rect r,Color color){var prior=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prior;}
        public bool Floor(Rect rect,RoomMapView.Box room,Texture2D emblems){
            if(!tiles)return false;
            GUI.DrawTextureWithTexCoords(rect,tiles,new Rect(0,0,room.w/8000,room.h/8000));
            float scale=rect.width/room.w,band=180*scale;
            var inset=new Rect(rect.x+500*scale,rect.y+500*scale,rect.width-1000*scale,rect.height-1000*scale);
            var blue=new Color(.10f,.24f,.36f,.85f);var gold=new Color(.73f,.58f,.30f,.8f);
            Fill(new Rect(inset.x,inset.y,inset.width,band),blue);Fill(new Rect(inset.x,inset.yMax-band,inset.width,band),blue);
            Fill(new Rect(inset.x,inset.y,band,inset.height),blue);Fill(new Rect(inset.xMax-band,inset.y,band,inset.height),blue);
            if(emblems){
                int variant=string.IsNullOrEmpty(room.id)?0:Mathf.Abs(room.id[0]-'A')%4;
                float split=578f/1254f;var uv=new Rect(variant%2*.5f,variant<2?1-split:0,.5f,variant<2?split:1-split);
                float size=6000*scale;var plaque=new Rect(rect.center.x-size/2,rect.center.y-size/2,size,size);
                Fill(new Rect(plaque.x-band,plaque.y-band,plaque.width+band*2,plaque.height+band*2),gold);
                GUI.DrawTextureWithTexCoords(plaque,emblems,uv);
            }
            return true;
        }
        public static void Wall(Rect rect,float scale){
            Fill(rect,new Color(.08f,.15f,.23f));
            float rim=Mathf.Min(Mathf.Min(rect.width,rect.height)*.16f,90*scale);
            var face=new Rect(rect.x+rim,rect.y+rim,Mathf.Max(0,rect.width-2*rim),Mathf.Max(0,rect.height-2*rim));
            Fill(face,new Color(.66f,.73f,.75f));
            Fill(new Rect(rect.x,rect.y,rect.width,rim),new Color(.9f,.79f,.51f));
            Fill(new Rect(rect.x,rect.y, rim,rect.height),new Color(.86f,.80f,.65f));
            float step=Mathf.Max(1,1500*scale);
            if(rect.width>=rect.height){for(float x=rect.x+step;x<rect.xMax;x+=step)Fill(new Rect(x,face.y,Mathf.Min(1.5f,rect.xMax-x),face.height),new Color(.22f,.32f,.38f));}
            else {for(float y=rect.y+step;y<rect.yMax;y+=step)Fill(new Rect(face.x,y,face.width,Mathf.Min(1.5f,rect.yMax-y)),new Color(.22f,.32f,.38f));}
        }
        public bool Exhibit(Rect footprint,int index,Rect? self){
            if(!exhibits)return false;
            // Atlas quadrants are cropped via UVs; the generated source remains untouched.
            var crop=crops[Mathf.Abs(index)%4];
            float height=footprint.width*crop.height/crop.width;
            var rect=new Rect(footprint.x,footprint.yMax-height,footprint.width,height);
            // The entire configured footprint stays visibly blocked, including behind the exhibit.
            Fill(footprint,new Color(.78f,.75f,.66f));
            if(tiles)GUI.DrawTextureWithTexCoords(footprint,tiles,new Rect(0,0,.5f,.5f));
            float edge=Mathf.Min(3,footprint.width*.04f);
            Fill(new Rect(footprint.x,footprint.y,footprint.width,edge),new Color(.82f,.71f,.44f));
            var prior=GUI.color;
            if(self.HasValue)GUI.color=new Color(prior.r,prior.g,prior.b,prior.a*RoomMapView.OcclusionOpacity(rect,self.Value,footprint.yMax,self.Value.yMax));
            GUI.DrawTextureWithTexCoords(rect,exhibits,new Rect(crop.x/1254,1-crop.yMax/1254,crop.width/1254,crop.height/1254),true);
            GUI.color=prior;return true;
        }
    }
}
