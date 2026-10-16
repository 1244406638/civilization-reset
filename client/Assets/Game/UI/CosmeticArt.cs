using System;
using System.Collections.Generic;
using UnityEngine;
namespace CivilizationReset {
 // Shared torso mounts, indexed by the existing eight-frame animation library.
 // Presentation only; no collider or movement property is accessible here.
 public sealed class CosmeticArt {
  readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
  static readonly Vector4[] Female={new Vector4(.07f,-0.59f,.23f,.25f),new Vector4(.015f,-0.59f,.24f,.24f),new Vector4(.05f,-0.6f,.24f,.24f),new Vector4(.0f,-0.57f,.24f,.24f),new Vector4(.02f,-0.57f,.23f,.24f),new Vector4(-.01f,-0.56f,.23f,.24f),new Vector4(.08f,-0.39f,.24f,.22f),new Vector4(-.11f,-0.33f,.25f,.22f)};
  static readonly Vector4[] Male={new Vector4(.06f,-0.59f,.25f,.28f),new Vector4(.01f,-0.59f,.25f,.27f),new Vector4(.06f,-0.59f,.25f,.27f),new Vector4(.06f,-0.56f,.26f,.28f),new Vector4(.07f,-0.56f,.25f,.27f),new Vector4(.07f,-0.56f,.25f,.27f),new Vector4(.03f,-0.37f,.26f,.24f),new Vector4(-.10f,-0.34f,.27f,.24f)};
  public static bool Known(string id){return id=="star-atlas"||id=="bronze-watch"||id=="frost-rover";}
  public static Vector2 BodyOffset(bool male,int frame,bool left){
   if(frame!=1&&frame!=2)return Vector2.zero;
   var mounts=male?Male:Female;var offset=new Vector2(mounts[0].x-mounts[frame].x,mounts[0].y-mounts[frame].y);
   if(left)offset.x=-offset.x;return offset;
  }
  public Texture2D Texture(string id){if(!Known(id))return null;Texture2D t;if(!textures.TryGetValue(id,out t)){t=Content.ContentAssets.Load<Texture2D>("Cosmetics/"+id);textures[id]=t;}return t;}
  public void Sheet(Rect area,string id){var t=Texture(id);if(t)GUI.DrawTexture(area,t,ScaleMode.ScaleToFit,true);}
  readonly BossAnimation frames=new BossAnimation(()=>0);
  public Texture FittedTexture(string id,bool male){var garment=Texture(id);var body=Content.ContentAssets.Load<Texture2D>("PlayerAnimations/"+(male?"M001":"F001"));return garment?CostumeFit.Get(id,male,body,garment):body;}
  public Rect FrameUV(bool male,int index){var a=frames.Load(male?"M001":"F001");if(a==null)return new Rect(0,0,1,1);var f=a.frames[Mathf.Clamp(index,0,7)];return new Rect(f.x/a.width,1-(f.y+f.h)/a.height,f.w/a.width,f.h/a.height);}
  public void Draw(string id,bool male,int frame,bool left,Vector2 feet,float height,bool stone=false){
   if(!Known(id))return;var a=frames.Load(male?"M001":"F001");if(a==null)return;var t=FittedTexture(id,male);if(!t)return;
   feet+=BodyOffset(male,frame,left)*height;var f=a.frames[Mathf.Clamp(frame,0,7)];float scale=height/a.reference_height;
   bool flip=left^f.faces_right;float pivot=flip?f.w-f.pivot_x:f.pivot_x;
   var rect=new Rect(feet.x-pivot*scale,feet.y-f.pivot_y*scale,f.w*scale,f.h*scale);var uv=FrameUV(male,frame);if(flip){uv.x+=uv.width;uv.width=-uv.width;}
   GUI.DrawTextureWithTexCoords(rect,stone?StoneTexture.Get(t):t,uv,true);
  }
 }
}
