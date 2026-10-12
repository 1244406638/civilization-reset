using System;
using System.Collections.Generic;
using UnityEngine;
namespace CivilizationReset {
 // Front-facing rigid-cutout development rig. No gameplay authority or colliders.
 // Back/side art and deformable skinning remain separate acceptance work.
 public sealed class ExplorerRig : MonoBehaviour {
  [Serializable] public sealed class Part {public int x,y,w,h;}
  [Serializable] public sealed class Sheet {public int width,height;public Part[] parts;}
  public static readonly string[] Actions={"idle","run","attack","hit","interact","hide_enter","hide_exit","eliminated"};
  public readonly Dictionary<string,Transform> Bones=new Dictionary<string,Transform>();
  readonly Dictionary<string,Vector3> rest=new Dictionary<string,Vector3>();readonly List<Sprite> sprites=new List<Sprite>();readonly List<SpriteRenderer> renderers=new List<SpriteRenderer>();
  Texture2D texture; Sheet sheet; public bool Built{get;private set;}
  Transform Bone(string name,string parent,float x,float y){var t=new GameObject(name).transform;t.SetParent(parent==null?transform:Bones[parent],false);t.localPosition=new Vector3(x,y,0);Bones[name]=t;rest[name]=t.localPosition;return t;}
  void PartAt(string bone,int index,float width,float height,int order,float px=.5f,float py=.92f){var p=sheet.parts[index];var sprite=Sprite.Create(texture,new Rect(p.x*(float)texture.width/sheet.width,(sheet.height-p.y-p.h)*(float)texture.height/sheet.height,p.w*(float)texture.width/sheet.width,p.h*(float)texture.height/sheet.height),new Vector2(px,py),100);sprites.Add(sprite);var go=new GameObject("art");go.transform.SetParent(Bones[bone],false);go.transform.localScale=new Vector3(width/(sprite.rect.width/100f),height/(sprite.rect.height/100f),1);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;renderers.Add(r);}
  public bool Build(){if(Built)return true;texture=Resources.Load<Texture2D>("PlayerRig/explorer-front-v1");var data=Resources.Load<TextAsset>("PlayerRig/explorer-front-v1");if(!texture||!data)return false;sheet=JsonUtility.FromJson<Sheet>(data.text);if(sheet?.parts==null||sheet.parts.Length!=16)return false;
   Bone("root",null,0,0);Bone("pelvis","root",0,.76f);Bone("spine","pelvis",0,.40f);Bone("head","spine",0,.39f);
   Bone("thigh_l","pelvis",-.10f,-.02f);Bone("shin_l","thigh_l",0,-.32f);Bone("foot_l","shin_l",0,-.34f);
   Bone("thigh_r","pelvis",.10f,-.02f);Bone("shin_r","thigh_r",0,-.32f);Bone("foot_r","shin_r",0,-.34f);
   Bone("upperarm_l","spine",-.19f,-.025f);Bone("forearm_l","upperarm_l",0,-.22f);Bone("hand_l","forearm_l",0,-.20f);
   Bone("upperarm_r","spine",.19f,-.025f);Bone("forearm_r","upperarm_r",0,-.22f);Bone("hand_r","forearm_r",0,-.20f);
   Bone("slot_head","head",0,.02f);Bone("slot_outfit","spine",0,0);Bone("slot_back","spine",0,-.04f);
   PartAt("slot_back",3,.38f,.45f,0);PartAt("thigh_l",12,.17f,.36f,1);PartAt("thigh_r",14,.17f,.36f,1);PartAt("shin_l",13,.18f,.36f,2);PartAt("shin_r",15,.18f,.36f,2);
   PartAt("pelvis",2,.35f,.24f,3);PartAt("spine",1,.40f,.44f,4);
   PartAt("upperarm_l",4,.16f,.26f,3);PartAt("forearm_l",5,.13f,.24f,5);PartAt("hand_l",6,.10f,.17f,6);
   PartAt("upperarm_r",8,.16f,.26f,3);PartAt("forearm_r",9,.13f,.24f,5);PartAt("hand_r",10,.10f,.17f,6);PartAt("head",0,.42f,.44f,7);
   Built=true;return true;
  }
  void Angle(string bone,float angle){Bones[bone].localRotation=Quaternion.Euler(0,0,angle);}
  public void Pose(string action,float time,bool stone=false,bool paused=false){if(!Build())return;foreach(var r in renderers)r.color=stone?new Color(.52f,.60f,.66f):Color.white;if(stone||paused)return;
   foreach(var pair in Bones){pair.Value.localPosition=rest[pair.Key];pair.Value.localRotation=Quaternion.identity;}
   float cycle=Mathf.Sin(time*2*Mathf.PI*1.6f),p=Mathf.Clamp01(time);
   if(action=="run"){Angle("thigh_l",cycle*24);Angle("thigh_r",-cycle*24);Angle("shin_l",Mathf.Max(0,-cycle)*26);Angle("shin_r",Mathf.Max(0,cycle)*26);Angle("upperarm_l",-cycle*24);Angle("upperarm_r",cycle*24);Bones["pelvis"].localPosition+=Vector3.up*Mathf.Abs(cycle)*.025f;}
   else if(action=="attack"){float strike=Mathf.Sin(p*Mathf.PI);Angle("upperarm_r",-100*strike);Angle("forearm_r",-35*strike);Angle("spine",-8*strike);}
   else if(action=="hit"){Angle("spine",14*Mathf.Sin(p*Mathf.PI));Angle("head",-12*Mathf.Sin(p*Mathf.PI));}
   else if(action=="interact"){Angle("upperarm_l",-35);Angle("upperarm_r",35);Angle("forearm_l",-35+cycle*5);Angle("forearm_r",35-cycle*5);}
   else if(action=="hide_enter"||action=="hide_exit"){float crouch=action=="hide_enter"?p:1-p;Bones["pelvis"].localPosition+=Vector3.down*crouch*.18f;Angle("thigh_l",-30*crouch);Angle("thigh_r",30*crouch);Angle("shin_l",45*crouch);Angle("shin_r",-45*crouch);}
   else if(action=="eliminated"){Angle("root",80*p);Bones["root"].localPosition=new Vector3(.55f*p,.05f*p,0);}
   else Bones["spine"].localPosition+=Vector3.up*Mathf.Sin(time*2)*.005f;
  }
  void OnDestroy(){foreach(var sprite in sprites)if(Application.isPlaying)Destroy(sprite);else DestroyImmediate(sprite);}
 }
}
