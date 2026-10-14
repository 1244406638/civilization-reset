using UnityEngine;
namespace CivilizationReset {
 public sealed class LootArt {
  readonly Texture2D atlas=MapScenery.OptionalTexture("WorldArt/M001-loot-v3");
  public static int Index(string kind,string variant){
   // Memory uses the existing UI05/memory_fragment reference via RoomMapView.
   switch(kind){case "health":return 1;case "box":return 2;case "relic":return variant=="RV01"?3:variant=="RV02"?4:variant=="RV03"?5:-1;default:return -1;}
  }
  public bool Draw(RoomGameplay.Point item,Rect rect){
   int index=Index(item.kind,item.variant);if(!atlas||index<0)return false;
   var uv=new Rect(index%3/3f,index<3?.5f:0,1f/3,.5f);
   // Dark offset makes pale jade and healing items readable against pale stone.
   var prior=GUI.color;GUI.color=new Color(0,.03f,.08f,.8f);
   GUI.DrawTextureWithTexCoords(new Rect(rect.x+2,rect.y+3,rect.width,rect.height),atlas,uv,true);
   GUI.color=prior;GUI.DrawTextureWithTexCoords(rect,atlas,uv,true);return true;
  }
 }
}
