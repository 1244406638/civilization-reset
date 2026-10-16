using System.Collections.Generic;
using UnityEngine;
namespace CivilizationReset {
 // Pixel-space tailoring against the existing 1536x1024 eight-pose atlas.
 // Each quad follows collar/waist; foreground polygons restore the original sleeve/hand.
 // This is a presentation layer, not a second animation library or gameplay geometry.
 public static class CostumeFit {
  static readonly Dictionary<string,RenderTexture> cache=new Dictionary<string,RenderTexture>();
  static Material layer;
  static Vector2[] Points(params float[] xy){var p=new Vector2[xy.Length/2];for(int i=0;i<p.Length;i++)p[i]=new Vector2(xy[i*2],xy[i*2+1]);return p;}
  static readonly Vector2[][] FemaleTorso={
   Points(157,209,235,225,256,344,151,344),
   Points(548,215,627,230,644,345,540,345),
   Points(942,213,1019,230,1034,343,926,343),
   Points(1304,216,1392,239,1399,347,1292,342),
   Points(143,722,230,731,247,843,139,842),
   Points(546,716,628,731,649,842,541,838),
   Points(939,794,1003,822,1034,898,911,899),
   Points(1290,815,1350,847,1378,927,1260,931)};
  static readonly Vector2[][] MaleTorso={
   Points(153,211,232,218,252,344,138,338),
   Points(548,215,626,224,645,342,527,340),
   Points(939,215,1013,225,1025,343,925,342),
   Points(1281,219,1394,239,1392,344,1265,342),
   Points(150,703,231,714,233,838,120,833),
   Points(541,709,622,719,640,836,518,830),
   Points(927,795,989,822,1018,900,882,915),
   Points(1282,811,1345,836,1366,919,1245,925)};
  static readonly Vector2[][] FemaleArms={
   Points(146,220,177,222,191,245,194,284,182,326,148,330,136,298,135,257),
   Points(551,224,576,223,593,243,599,276,624,292,639,300,662,309,660,331,637,337,610,326,580,325,557,310,545,277),
   Points(947,222,972,223,986,241,994,271,1023,286,1059,292,1064,313,1047,326,1017,319,978,315,951,297,940,268),
   Points(1271,192,1305,191,1320,211,1311,231,1334,240,1333,264,1307,266,1259,251,1245,226),
   Points(139,739,163,736,178,752,182,770,196,774,196,797,178,812,151,834,122,824,120,792),
   Points(544,733,573,734,589,750,589,788,575,828,543,834,529,810,529,773),
   Points(946,805,968,807,985,831,984,851,1008,853,1022,861,1022,883,992,893,952,894,923,880,923,848),
   Points(1296,832,1319,836,1339,865,1353,884,1387,903,1384,923,1361,932,1328,915,1297,899,1284,869)};
  static readonly Vector2[][] MaleArms={
   Points(145,222,172,224,187,244,187,278,179,320,149,331,130,315,128,282),
   Points(541,224,570,226,585,245,583,280,570,325,540,334,514,321,518,280),
   Points(941,224,966,226,980,245,978,271,1006,276,1041,273,1056,283,1055,301,1038,313,1007,309,973,318,946,311,932,284),
   Points(1217,211,1240,198,1263,193,1278,207,1275,226,1299,241,1295,270,1268,279,1230,269,1206,250,1204,230),
   Points(198,708,235,708,268,710,307,710,330,715,359,711,377,725,374,743,351,749,328,743,308,751,269,760,228,765,177,772),
   Points(531,723,557,719,577,740,579,773,565,813,533,823,506,804,509,767),
   Points(928,806,956,804,973,832,974,864,962,904,969,929,985,956,972,979,950,972,933,940,913,916,901,872),
   Points(1286,827,1312,827,1331,845,1334,866,1363,884,1387,889,1397,909,1388,928,1366,923,1349,904,1319,895,1291,884,1270,861)};
  public static Texture Get(string id,bool male,Texture body,Texture garment){
   if(!body||!garment)return body;
   string key=(male?"M/":"F/")+id+"/"+body.GetInstanceID()+"/"+garment.GetInstanceID();RenderTexture result;
   if(cache.TryGetValue(key,out result)&&result)return result;
   if(!layer){var shader=Resources.Load<Shader>("Cosmetics/CostumeLayer");if(!shader)return body;layer=new Material(shader);}
   result=new RenderTexture(body.width,body.height,0,RenderTextureFormat.ARGB32){filterMode=FilterMode.Bilinear};result.Create();
   var previous=RenderTexture.active;
   try {
    Graphics.Blit(body,result);RenderTexture.active=result;GL.PushMatrix();
    try {
     GL.LoadPixelMatrix(0,1536,1024,0);
     var torso=male?MaleTorso:FemaleTorso;var arms=male?MaleArms:FemaleArms;
     // Front view follows the base character's three-quarter chest. Transparent sheet margins are excluded.
     var uv=Points(.063f,.89f,.296f,.89f,.296f,.13f,.063f,.13f);
     for(int frame=0;frame<8;frame++){
      Paint(torso[frame],uv,garment);
      var original=new Vector2[arms[frame].Length];for(int i=0;i<original.Length;i++)original[i]=new Vector2(arms[frame][i].x/1536,1-arms[frame][i].y/1024);
      Paint(arms[frame],original,body);
      if(frame>=6){
       var legs=male?(frame==6?Points(990,847,1024,843,1052,860,1059,892,1043,929,994,947,960,929,965,890):Points(1335,902,1374,892,1425,913,1450,936,1428,970,1361,949,1300,940))
        :(frame==6?Points(1024,866,1050,853,1077,862,1082,888,1065,921,1024,953,991,953,972,939,987,913):Points(1329,918,1357,912,1387,923,1435,943,1421,976,1379,965,1329,947));
       var legUV=new Vector2[legs.Length];for(int i=0;i<legs.Length;i++)legUV[i]=new Vector2(legs[i].x/1536,1-legs[i].y/1024);Paint(legs,legUV,body);
      }
     }
    } finally {GL.PopMatrix();}
   } finally {RenderTexture.active=previous;}
   cache[key]=result;return result;
  }
  static void Paint(Vector2[] p,Vector2[] uv,Texture texture){
   layer.mainTexture=texture;layer.SetPass(0);GL.Begin(GL.TRIANGLES);
   // Polygons follow the sleeve outline; a center fan avoids a long diagonal across a bent elbow.
   Vector2 center=Vector2.zero,centerUV=Vector2.zero;for(int i=0;i<p.Length;i++){center+=p[i];centerUV+=uv[i];}center/=p.Length;centerUV/=p.Length;
   for(int i=0;i<p.Length;i++){Vertex(center,centerUV);Vertex(p[i],uv[i]);Vertex(p[(i+1)%p.Length],uv[(i+1)%p.Length]);}GL.End();
  }
  static void Vertex(Vector2 p,Vector2 uv){GL.TexCoord2(uv.x,uv.y);GL.Vertex3(p.x,p.y,0);}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset(){foreach(var t in cache.Values)if(t){t.Release();Object.Destroy(t);}cache.Clear();if(layer)Object.Destroy(layer);layer=null;}
 }
}
