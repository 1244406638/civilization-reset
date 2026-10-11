using System.Collections.Generic;
using UnityEngine;
namespace CivilizationReset {
 public static class StoneTexture {
  static readonly Dictionary<Texture,RenderTexture> cache=new Dictionary<Texture,RenderTexture>();static Material material;
  public static Texture Get(Texture source){if(!source)return source;RenderTexture result;if(cache.TryGetValue(source,out result)&&result)return result;
   if(!material){var shader=Resources.Load<Shader>("Cosmetics/StoneSprite");if(!shader)return source;material=new Material(shader);}
   result=new RenderTexture(source.width,source.height,0,RenderTextureFormat.ARGB32){filterMode=FilterMode.Bilinear};result.Create();var active=RenderTexture.active;Graphics.Blit(source,result,material);RenderTexture.active=active;cache[source]=result;return result;
  }
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset(){foreach(var t in cache.Values)if(t){t.Release();Object.Destroy(t);}cache.Clear();if(material)Object.Destroy(material);material=null;}
 }
}
