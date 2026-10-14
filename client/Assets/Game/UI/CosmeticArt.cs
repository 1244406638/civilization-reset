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
  public void Draw(string id,bool male,int frame,bool left,Vector2 feet,float height,bool stone=false){var t=Texture(id);if(!t)return;feet+=BodyOffset(male,frame,left)*height;var a=(male?Male:Female)[Mathf.Clamp(frame,0,7)];float x=left?-a.x:a.x;var rect=new Rect(feet.x+(x-a.z/2)*height,feet.y+a.y*height,a.z*height,a.w*height);
   // Side view occupies the middle third. Every outfit uses exactly the same mounts.
   var matrix=GUI.matrix;if(frame>=6)GUIUtility.RotateAroundPivot((frame==6?18:28)*(left?-1:1),rect.center);
   // Source side-view faces left; the base character faces right.
   GUI.DrawTextureWithTexCoords(rect,stone?StoneTexture.Get(t):t,left?new Rect(1f/3,0,1f/3,1):new Rect(2f/3,0,-1f/3,1),true);GUI.matrix=matrix;
  }
 }
}
