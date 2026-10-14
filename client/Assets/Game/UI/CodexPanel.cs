using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset {
 public sealed class CodexPanel:MonoBehaviour {
  [Serializable] public sealed class Card {public string title,speaker,text;}
  [Serializable] public sealed class Source {public string title,url;}
  [Serializable] public sealed class Detail {public string entry_id,title,category,category_note,content_version,review_state,trigger_id,trigger_version;public bool unlocked,read,story_available,trigger_read;public Card[] cards;public Source[] sources;}
  [Serializable] sealed class Reply {public Detail data;}
  [Serializable] sealed class CatalogReply {public LobbyView.CodexCatalog data;}
  [Serializable] sealed class Spirit {public string name;public bool unlocked,era_open,codex_owned,category_acknowledged;}
  [Serializable] sealed class Spirits {public Spirit[] items;}
  [Serializable] sealed class SpiritReply {public Spirits data;}
  [Serializable] sealed class Ack {public string content_version;}
  [Serializable] sealed class StoryAck {public string trigger_version;}
  [Serializable] sealed class StoryReceipt {public string trigger_id,trigger_version;public bool acknowledged;}
  [Serializable] sealed class StoryReply {public StoryReceipt data;}
  static bool CanRecordStory(Detail d){return d!=null&&d.unlocked&&d.story_available&&!d.trigger_read&&d.trigger_id=="codex-"+d.entry_id&&!string.IsNullOrEmpty(d.trigger_version);}
  static bool ValidStoryReceipt(long code,string body,Detail d){
   if(code!=200||d==null)return false;
   try{var receipt=JsonUtility.FromJson<StoryReply>(body)?.data;return receipt!=null&&receipt.acknowledged&&receipt.trigger_id==d.trigger_id&&receipt.trigger_version==d.trigger_version;}catch{return false;}
  }
  MonoBehaviour owner;string token,status="正在读取…",category="全部";bool busy;int index,card;Vector2 scroll,listScroll;bool showDetail;Detail detail;LobbyView.CodexCatalog catalog;Spirits spirits;UnityWebRequest request;Font font;Texture2D background,buttonTexture;
  public static void Open(MonoBehaviour owner,string token){if(FindObjectOfType<CodexPanel>())return;var p=new GameObject("Codex stories").AddComponent<CodexPanel>();p.owner=owner;p.token=token;p.StartCoroutine(p.Load());}
  void Awake(){buttonTexture=Content.ContentAssets.Load<Texture2D>("UI06/btn_secondary_normal");background=Content.ContentAssets.Load<Texture2D>("UI06/panel_celestial");font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");var root=new GameObject("Input shield",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));root.transform.SetParent(transform);var c=root.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=108;var r=new GameObject("Shade",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();r.SetParent(root.transform,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.GetComponent<Image>().color=new Color(0,0,0,.8f);}
  void Update(){if(!owner||!owner.isActiveAndEnabled||Input.GetKeyDown(KeyCode.Escape))Destroy(gameObject);}
  void OnDestroy(){if(request!=null)request.Abort();}
  void OnGUI(){
   var old=GUI.skin.font;var matrix=GUI.matrix;var enabled=GUI.enabled;int depth=GUI.depth;
   try{
    GUI.skin.font=font;GUI.depth=-501;var safe=Screen.safeArea;float scale=Mathf.Max(1,Mathf.Min(safe.width/1280f,safe.height/720f));
    GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,Vector3.one*scale);
    float width=safe.width/scale,height=safe.height/scale;bool compact=width<900;float inset=compact?32:65;
    var panel=new Rect(Mathf.Max(8,(width-1120)/2),8,Mathf.Min(width-16,1120),height-16);Nine(panel,background);
    var ink=new Color(.06f,.2f,.34f);int size=SettingsRuntime.LargeText?22:compact?16:21;
    var label=new GUIStyle(GUI.skin.label){font=font,fixedHeight=0,fontSize=size,wordWrap=true,richText=false,normal={textColor=ink}};
    var button=new GUIStyle(GUI.skin.button){font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChineseBold")??font,fontSize=SettingsRuntime.LargeText?22:18,wordWrap=true,richText=false,padding=new RectOffset(15,15,3,3),normal={background=buttonTexture,textColor=ink},hover={background=buttonTexture,textColor=ink},active={background=buttonTexture,textColor=ink}};
    GUI.Label(new Rect(panel.x+inset,panel.y+25,panel.width-2*inset,38),"文明图鉴 · 故事回看",new GUIStyle(label){font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChineseBold")??font,fontSize=compact?24:28,alignment=TextAnchor.MiddleCenter});
    float x=panel.x+inset,w=panel.width-2*inset,top=panel.y+72,bottom=panel.yMax-88;
    if(compact){
     if(GUI.Button(new Rect(x,top,w/2-4,44),"条目目录",button))showDetail=false;
     if(GUI.Button(new Rect(x+w/2+4,top,w/2-4,44),"故事说明",button))showDetail=true;
     top+=52;
     if(showDetail)DrawDetail(new Rect(x,top,w,bottom-top),label,button);else DrawCatalog(new Rect(x,top,w,bottom-top),label,button,true);
    }else{
     float listWidth=280;DrawCatalog(new Rect(x,top,listWidth,bottom-top),label,button,false);
     DrawDetail(new Rect(x+listWidth+24,top,w-listWidth-24,bottom-top),label,button);
    }
    float footerWidth=Mathf.Min(230,(panel.width-2*inset-12)/2);
    GUI.enabled=!busy;if(GUI.Button(new Rect(panel.center.x-footerWidth-6,panel.yMax-78,footerWidth,48),busy?"读取中…":"刷新重试",button))StartCoroutine(Load());
    GUI.enabled=true;if(GUI.Button(new Rect(panel.center.x+6,panel.yMax-78,footerWidth,48),"返回大厅",button))Destroy(gameObject);
   }finally{GUI.matrix=matrix;GUI.skin.font=old;GUI.enabled=enabled;GUI.depth=depth;}
  }
  void DrawCatalog(Rect rect,GUIStyle label,GUIStyle button,bool compact){
   GUILayout.BeginArea(rect);listScroll=GUILayout.BeginScrollView(listScroll,false,false);
   GUI.enabled=!busy;string[] categories={"全部","MYTH","RELIC","LITERATURE","ORIGINAL"},names={"全部","神话","文物","文学意象","原创"};
   for(int i=0;i<5;i++){
    if(i%2==0)GUILayout.BeginHorizontal();
    if(GUILayout.Button(names[i]+(category==categories[i]?" ✓":""),button,GUILayout.Height(44))){category=categories[i];index=0;SelectFirst();}
    if(i%2==1||i==4)GUILayout.EndHorizontal();
   }
   GUILayout.Space(8);int count=0;
   foreach(var entry in catalog?.items??new LobbyView.CodexEntry[0]){
    if(category!="全部"&&entry.category!=category)continue;count++;
    string caption=entry.title+" · "+(entry.unlocked?"已拥有":"未解锁");
    if(GUILayout.Button(caption,button,GUILayout.MinHeight(SettingsRuntime.LargeText?64:52))){index=Array.IndexOf(catalog.items,entry);showDetail=compact;StartCoroutine(Read());}
   }
   GUI.enabled=true;if(count==0)GUILayout.Label(busy?"正在读取目录…":catalog==null?"目录读取失败，请重试。":"暂无此类条目。",label);
   GUILayout.EndScrollView();GUILayout.EndArea();
  }
  static void Text(string value,GUIStyle style,float width){value=value??"";GUILayout.Label(value,style,GUILayout.Height(Mathf.Ceil(style.CalcHeight(new GUIContent(value),width))+8));}
  void DrawDetail(Rect rect,GUIStyle label,GUIStyle button){
   float textWidth=rect.width-24;
   GUILayout.BeginArea(rect);scroll=GUILayout.BeginScrollView(scroll,false,false);
   if(detail!=null){
    Text(detail.title+" · "+detail.category,label,textWidth);
    Text(detail.category_note,label,textWidth);GUILayout.Space(8);
    Text(detail.unlocked?"已拥有":"未解锁 · 可预览已提供的内容",label,textWidth);
    Text(detail.review_state=="pending"?"开发故事草稿 · 人工审核待完成":"故事回看",label,textWidth);
    if(detail.cards!=null&&detail.cards.Length==4){
     var v=detail.cards[Mathf.Clamp(card,0,3)];GUILayout.Space(10);Text((card+1)+" / 4  "+v.title+" · "+v.speaker,label,textWidth);Text(v.text,label,textWidth);
     GUI.enabled=!busy;GUILayout.BeginHorizontal();if(GUILayout.Button("上一张",button,GUILayout.Height(44))){card=(card+3)%4;scroll=Vector2.zero;}if(GUILayout.Button("下一张",button,GUILayout.Height(44))){card=(card+1)%4;scroll=Vector2.zero;}GUILayout.EndHorizontal();GUI.enabled=true;
    }else Text("该版本故事尚未发布。",label,textWidth);
    foreach(var source in detail.sources??new Source[0]){GUILayout.Space(10);Text("资料来源："+source.title+"\n"+source.url,label,textWidth);}
    GUI.enabled=!busy&&detail.unlocked&&detail.story_available;
    GUILayout.BeginHorizontal();GUILayout.FlexibleSpace();
    if(GUILayout.Button(detail.read?"类别说明已确认":"确认已阅读类别说明",button,GUILayout.Height(48),GUILayout.Width(Mathf.Min(340,textWidth))))StartCoroutine(Confirm());
    GUILayout.FlexibleSpace();GUILayout.EndHorizontal();GUI.enabled=true;
    GUILayout.Space(8);GUI.enabled=!busy&&CanRecordStory(detail);
    GUILayout.BeginHorizontal();GUILayout.FlexibleSpace();
    if(GUILayout.Button(detail.trigger_read?"故事回看已记录":"记录本次故事回看",button,GUILayout.MinHeight(48),GUILayout.Width(Mathf.Min(340,textWidth))))StartCoroutine(ConfirmStory());
    GUILayout.FlexibleSpace();GUILayout.EndHorizontal();GUI.enabled=true;
    Text("回看记录不代替类别说明确认，不发放奖励。",label,textWidth);
   }
   GUILayout.Space(8);Text(status,label,textWidth);
   var spirit=spirits?.items!=null&&spirits.items.Length>0?spirits.items[0]:null;
   Text(spirit==null?"英灵状态待读取":spirit.name+" · "+(spirit.unlocked?"已解锁（仅收藏故事）":"未解锁：需 E005 开放、正式带出 C006、阅读确认")+"；无战斗加成。",label,textWidth);
   GUILayout.Space(8);GUILayout.EndScrollView();GUILayout.EndArea();
  }
  static void Nine(Rect r,Texture2D t){if(!t)return;float border=Mathf.Min(70,r.height/5);float[] x={r.x,r.x+border,r.xMax-border,r.xMax},y={r.y,r.y+border,r.yMax-border,r.yMax};float[] u={0,300f/t.width,1-320f/t.width,1},v={1,1-240f/t.height,220f/t.height,0};for(int a=0;a<3;a++)for(int b=0;b<3;b++)GUI.DrawTextureWithTexCoords(new Rect(x[a],y[b],x[a+1]-x[a],y[b+1]-y[b]),t,new Rect(u[a],v[b+1],u[a+1]-u[a],v[b]-v[b+1]),true);}
  IEnumerator Fetch(string path,string body,Action<long,string> done){string url;if(!ServiceEndpoint.TryUrl(path,out url)){done(0,null);yield break;}using(var r=new UnityWebRequest(url,body==null?"GET":"POST")){request=r;r.timeout=8;r.downloadHandler=new DownloadHandlerBuffer();if(body!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.SetRequestHeader("Content-Type","application/json");}yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);request=null;done(r.responseCode,r.downloadHandler.text);}}
  IEnumerator Load(){if(busy)yield break;busy=true;catalog=null;detail=null;spirits=null;scroll=Vector2.zero;status="正在读取…";yield return Fetch("/v1/profile/codex",null,(c,b)=>{try{if(c==200)catalog=JsonUtility.FromJson<CatalogReply>(b).data;}catch{}});busy=false;if(catalog?.items==null){catalog=null;status="读取失败，请重试。";yield break;}SelectFirst();}
  void SelectFirst(){detail=null;scroll=Vector2.zero;for(int i=0;i<(catalog?.items?.Length??0);i++)if(category=="全部"||catalog.items[i].category==category){index=i;StartCoroutine(Read());return;}status="暂无此类条目。";}
  IEnumerator Read(){if(busy||catalog?.items==null)yield break;busy=true;detail=null;status="正在读取…";card=0;scroll=Vector2.zero;yield return Fetch("/v1/content/codex/"+catalog.items[index].entry_id,null,(c,b)=>{try{if(c==200)detail=JsonUtility.FromJson<Reply>(b).data;}catch{}});yield return ReadSpirits();status=detail==null?"读取失败，请重试。":"故事卡可随时回看；未配置视频，不影响阅读和奖励。";busy=false;}
  IEnumerator ReadSpirits(){spirits=null;yield return Fetch("/v1/profile/spirits",null,(c,b)=>{try{if(c==200)spirits=JsonUtility.FromJson<SpiritReply>(b).data;}catch{}});}
  IEnumerator ConfirmStory(){
   if(busy||!CanRecordStory(detail))yield break;
   busy=true;var current=detail;bool saved=false;status="正在保存回看记录…";
   yield return Fetch("/v1/profile/story-triggers/"+Uri.EscapeDataString(current.trigger_id)+"/ack",JsonUtility.ToJson(new StoryAck{trigger_version=current.trigger_version}),(c,b)=>saved=ValidStoryReceipt(c,b,current));
   if(saved&&detail==current)current.trigger_read=true;
   status=saved?"故事回看已保存，可随时重读。":"回看记录未确认保存，请重试；若内容版本已更新，请刷新。";busy=false;
  }
  IEnumerator Confirm(){if(busy||detail==null||!detail.unlocked||!detail.story_available)yield break;busy=true;long code=0;yield return Fetch("/v1/profile/codex/"+detail.entry_id+"/ack",JsonUtility.ToJson(new Ack{content_version=detail.content_version}),(c,b)=>code=c);if(code==200)detail.read=true;yield return ReadSpirits();status=code==200?"阅读确认已保存。":"确认失败，可能版本或解锁状态已变化，请刷新。";busy=false;}
 }
}
