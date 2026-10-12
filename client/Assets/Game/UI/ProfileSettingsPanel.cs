using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset {
 public sealed partial class ProfileSettingsPanel:MonoBehaviour {
  ProfileSettingsClient client;MonoBehaviour owner;Action<string> action;Func<bool> trainingAllowed;Button training;RectTransform panel,body,viewport;Text status;Font font;Sprite plate,buttonArt;Vector2 size;bool large;
  readonly Dictionary<string,Slider> sliders=new Dictionary<string,Slider>();readonly Dictionary<string,Text> values=new Dictionary<string,Text>();
  public static void Open(MonoBehaviour owner,ProfileSettingsClient client,Action<string> action,Func<bool> trainingAllowed=null){if(!client)return;if(FindObjectOfType<ProfileSettingsPanel>())return;var go=new GameObject("Profile settings",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;var p=go.AddComponent<ProfileSettingsPanel>();p.owner=owner;p.client=client;p.action=action;p.trainingAllowed=trainingAllowed;p.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");p.Build();}
  RectTransform Rect(string name,Transform parent,float x,float y,float w,float h){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
  Text Label(string name,Transform root,string text,float x,float y,float w,float h,int pts=20){var t=Rect(name,root,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.text=text;t.fontSize=pts+(SettingsRuntime.LargeText?3:0);t.color=new Color(.06f,.2f,.34f);t.alignment=TextAnchor.MiddleLeft;t.verticalOverflow=VerticalWrapMode.Overflow;t.supportRichText=false;t.raycastTarget=false;return t;}
  Button Button(Transform root,string label,float x,float y,float w,Action pressed){var rect=Rect(label,root,x,y,w,44);var image=rect.gameObject.AddComponent<Image>();if(!buttonArt){var tex=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI06/btn_secondary_normal");buttonArt=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100);}image.sprite=buttonArt;var button=rect.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>pressed());var text=Label("Caption",rect,label,6,0,w-12,44,17);text.color=new Color(.06f,.2f,.34f);text.alignment=TextAnchor.MiddleCenter;return button;}
  void Build(){
   foreach(Transform child in transform){child.gameObject.SetActive(false);Destroy(child.gameObject);}sliders.Clear();values.Clear();size=new Vector2(Screen.width,Screen.height);large=SettingsRuntime.LargeText;
   float density=Application.isMobilePlatform&&Screen.dpi>0?Mathf.Clamp(Screen.dpi/160f,1,4):1;GetComponent<CanvasScaler>().scaleFactor=density;var scrim=Rect("Scrim",transform,0,0,Screen.width/density,Screen.height/density).gameObject.AddComponent<Image>();scrim.color=new Color(0,0,0,.7f);
   var pixels=Screen.safeArea;var safe=new Rect(pixels.x/density,pixels.y/density,pixels.width/density,pixels.height/density);float w=Mathf.Min(900,safe.width-24),h=Mathf.Min(720,safe.height-20);panel=Rect("Settings panel",transform,safe.x+(safe.width-w)/2,Screen.height/density-safe.y-safe.height+(safe.height-h)/2,w,h);
   if(!plate){var tex=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI06/panel_celestial");plate=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),400,0,SpriteMeshType.FullRect,new Vector4(300,240,320,220));}
   var background=panel.gameObject.AddComponent<Image>();background.sprite=plate;background.type=Image.Type.Sliced;
   Label("Title",panel,"设置",68,22,w-136,40,27);status=Label("Save status",panel,"",42,65,w-84,36,16);
   viewport=Rect("Viewport",panel,32,105,w-64,Mathf.Max(55,h-218));viewport.gameObject.AddComponent<RectMask2D>();var touch=viewport.gameObject.AddComponent<Image>();touch.color=Color.clear;
   var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.viewport=viewport;body=Rect("Rows",viewport,0,0,w-64,930);scroll.content=body;float width=w-64;Label("Scroll hint",panel,"上下滑动查看更多",w-202,24,160,32,14);
   Volume("music_volume","音乐音量",0,width);Volume("effects_volume","音效音量",80,width);
   Choice("quality","画质",160,width,new[]{"low","standard","high"},new[]{"低","标准","高"});
   Choice("text_size","设置页文字",240,width,new[]{"standard","large"},new[]{"标准","大"});
   Choice("control_layout","操作布局",320,width,new[]{"default","left_handed"},new[]{"默认：左摇杆","左手：右摇杆"});
   Label("Vibration",body,"振动：当前平台未接入，暂不可用",0,400,width,44,18);
   Label("Scope",body,"音乐与音效音量即时生效。文字大小当前仅适配本设置页。左手布局将动作按钮移到左侧。",0,452,width,110,17);
   Button(body,"用户协议",0,580,(width-12)/2,()=>OpenPolicy(false));Button(body,"隐私说明",(width+12)/2,580,(width-12)/2,()=>OpenPolicy(true));
   Button(body,"问题反馈",0,638,width,OpenFeedback);
   Button(body,"清理资源缓存",0,696,width,CleanResourceCache);
   cacheStatus=Label("Cache status",body,cacheMessage,0,748,width,135,17);
   float bw=(w-88)/3;Button(panel,"重试保存",32,h-106,bw,()=>client.Retry());Button(panel,"账号与退出",44+bw,h-106,bw,()=>Route("AccountSettingsRequested"));training=Button(panel,"再次训练",56+bw*2,h-106,bw,()=>Route("TrainingRequested"));
   Button(panel,"返回大厅",32,h-56,w-64,()=>Destroy(gameObject));Refresh();
  }
  void Volume(string key,string title,float y,float width){Label(key+" label",body,title,0,y,width,30);var row=Rect(key,body,0,y+35,width-72,44);var bg=row.gameObject.AddComponent<Image>();bg.color=Color.clear;var track=Rect("Track",row,0,11,width-72,22).gameObject.AddComponent<Image>();track.color=new Color(.65f,.73f,.8f);var slider=row.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=1;
   var fill=Rect("Fill",row,0,0,width-72,26);fill.gameObject.AddComponent<Image>().color=new Color(.12f,.4f,.65f);fill.anchorMin=new Vector2(0,.25f);fill.anchorMax=new Vector2(1,.75f);fill.sizeDelta=Vector2.zero;fill.anchoredPosition=Vector2.zero;slider.fillRect=fill;
   var handle=Rect("Handle",row,0,0,24,32);var image=handle.gameObject.AddComponent<Image>();image.color=new Color(.85f,.65f,.27f);handle.anchorMin=Vector2.zero;handle.anchorMax=new Vector2(0,1);handle.pivot=new Vector2(.5f,.5f);handle.sizeDelta=new Vector2(24,0);handle.anchoredPosition=Vector2.zero;slider.handleRect=handle;slider.targetGraphic=image;
   slider.onValueChanged.AddListener(value=>client.Change(key,value));sliders[key]=slider;values[key]=Label(key+" value",body,"",width-66,y+35,66,44,18);
  }
  void Choice(string key,string title,float y,float width,string[] options,string[] captions){Label(key+" label",body,title,0,y,width,30);float bw=(width-(options.Length-1)*8)/options.Length;for(int i=0;i<options.Length;i++){string v=options[i];var b=Button(body,captions[i],i*(bw+8),y+32,bw,()=>client.Change(key,v));values[key+":"+v]=b.GetComponentInChildren<Text>();}}
  void Refresh(){if(policyOpen||feedbackOpen)return;if(training)training.interactable=trainingAllowed==null||trainingAllowed();status.text=client.Sync.Status;var data=client.Sync.Local;foreach(var pair in sliders){object val;float n=data.TryGetValue(pair.Key,out val)?Convert.ToSingle(val):pair.Key=="music_volume"?SettingsRuntime.Music:SettingsRuntime.Effects;pair.Value.SetValueWithoutNotify(n);values[pair.Key].text=Mathf.RoundToInt(n*100)+"%";}foreach(var pair in values){int split=pair.Key.IndexOf(':');if(split<0)continue;string field=pair.Key.Substring(0,split),option=pair.Key.Substring(split+1);object val;bool selected=data.TryGetValue(field,out val)&&(string)val==option;pair.Value.color=selected?new Color(.7f,.35f,.02f):new Color(.06f,.2f,.34f);}}
  string cacheMessage="仅清理未引用的资源，不影响账号、角色和设置。";Text cacheStatus;
  void CleanResourceCache(){var result=Content.ContentCache.CleanRegistered();cacheMessage=result.caches==0?"当前没有已接入的资源缓存，无需清理。":"已清理 "+result.removed+" 个文件（"+result.bytes+" 字节）。"+(result.busy>0?" 正在使用的缓存已保留，请稍后再试。":"")+(result.failed>0?" 部分缓存校验或清理失败，已保留未删除文件。":"");if(cacheStatus)cacheStatus.text=cacheMessage;}
  void Route(string evt){Destroy(gameObject);action(evt);}
  void Update(){if(!owner||!owner.isActiveAndEnabled||!client){Destroy(gameObject);return;}if(size!=new Vector2(Screen.width,Screen.height)||large!=SettingsRuntime.LargeText){Build();if(policyOpen)DrawPolicy();else if(feedbackOpen)DrawFeedback();}Refresh();if(Input.GetKeyDown(KeyCode.Escape)){if(policyOpen)ClosePolicy();else if(feedbackOpen)CloseFeedback();else Destroy(gameObject);}}
  void OnDestroy(){CancelPolicy();CancelFeedback();if(plate)Destroy(plate);if(buttonArt)Destroy(buttonArt);}
 }
}
