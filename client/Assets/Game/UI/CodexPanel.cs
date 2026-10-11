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
  [Serializable] public sealed class Detail {public string entry_id,title,category,category_note,content_version,review_state;public bool unlocked,read,story_available;public Card[] cards;public Source[] sources;}
  [Serializable] sealed class Reply {public Detail data;}
  [Serializable] sealed class CatalogReply {public LobbyView.CodexCatalog data;}
  [Serializable] sealed class Spirit {public string name;public bool unlocked,era_open,codex_owned,category_acknowledged;}
  [Serializable] sealed class Spirits {public Spirit[] items;}
  [Serializable] sealed class SpiritReply {public Spirits data;}
  [Serializable] sealed class Ack {public string content_version;}
  MonoBehaviour owner;string token,status="正在读取…",category="全部";bool busy;int index,card;Vector2 scroll;Detail detail;LobbyView.CodexCatalog catalog;Spirits spirits;UnityWebRequest request;Font font;Texture2D background,buttonTexture;
  public static void Open(MonoBehaviour owner,string token){if(FindObjectOfType<CodexPanel>())return;var p=new GameObject("Codex stories").AddComponent<CodexPanel>();p.owner=owner;p.token=token;p.StartCoroutine(p.Load());}
  void Awake(){buttonTexture=Content.ContentAssets.Load<Texture2D>("UI06/btn_secondary_normal");background=Content.ContentAssets.Load<Texture2D>("UI06/panel_celestial");font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");var root=new GameObject("Input shield",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));root.transform.SetParent(transform);var c=root.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=108;var r=new GameObject("Shade",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();r.SetParent(root.transform,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.GetComponent<Image>().color=new Color(0,0,0,.8f);}
  void Update(){if(!owner||!owner.isActiveAndEnabled||Input.GetKeyDown(KeyCode.Escape))Destroy(gameObject);}
  void OnDestroy(){if(request!=null)request.Abort();}
  void OnGUI(){var old=GUI.skin.font;GUI.skin.font=font;GUI.depth=-501;float s=Mathf.Min(Screen.width/1100f,Screen.height/700f);var matrix=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1100*s)/2,(Screen.height-700*s)/2),Quaternion.identity,Vector3.one*s);
   var label=new GUIStyle(GUI.skin.label){fontSize=21,wordWrap=true,normal={textColor=new Color(.06f,.2f,.34f)}};var button=new GUIStyle(GUI.skin.button){fontSize=20,normal={background=buttonTexture,textColor=new Color(.06f,.2f,.34f)},hover={background=buttonTexture,textColor=new Color(.06f,.2f,.34f)},active={background=buttonTexture,textColor=new Color(.06f,.2f,.34f)}};Nine(new Rect(20,20,1060,660),background);GUI.Label(new Rect(100,55,900,36),"文明图鉴 · 英灵与故事回看",new GUIStyle(label){fontSize=26,alignment=TextAnchor.MiddleCenter});
   GUI.enabled=!busy;string[] categories={"全部","MYTH","RELIC","LITERATURE","ORIGINAL"},names={"全部","神话","文物","文学意象","原创"};for(int i=0;i<5;i++)if(GUI.Button(new Rect(55+i*145,108,135,38),names[i]+(category==categories[i]?" ✓":""),button)){category=categories[i];index=0;SelectFirst();}
   if(GUI.Button(new Rect(825,108,200,38),"刷新",button))StartCoroutine(Load());
   int y=160;foreach(var e in catalog?.items??new LobbyView.CodexEntry[0]){if(category!="全部"&&e.category!=category)continue;if(GUI.Button(new Rect(55,y,270,48),e.title+(e.unlocked?"":" · 未解锁"),button)){index=Array.IndexOf(catalog.items,e);StartCoroutine(Read());}y+=57;}
   GUI.enabled=true;
   scroll=GUI.BeginScrollView(new Rect(350,155,675,330),scroll,new Rect(0,0,645,650));
   if(detail!=null){GUI.Label(new Rect(0,0,640,42),detail.title+" · "+detail.category,label);GUI.Label(new Rect(0,48,640,110),detail.category_note,label);GUI.Label(new Rect(0,161,640,35),detail.review_state=="pending"?"开发故事草稿 · 人工审核待完成":"故事回看",label);
    if(detail.cards!=null&&detail.cards.Length==4){var v=detail.cards[card];GUI.Label(new Rect(0,209,640,42),(card+1)+" / 4  "+v.title+" · "+v.speaker,label);GUI.Label(new Rect(0,255,640,165),v.text,label);}else GUI.Label(new Rect(0,209,640,80),"该版本故事尚未发布。",label);
    int sy=440;foreach(var src in detail.sources??new Source[0]){GUI.Label(new Rect(0,sy,640,90),"资料来源："+src.title+"\n"+src.url,label);sy+=95;}}
   GUI.EndScrollView();GUI.enabled=!busy&&detail?.cards!=null&&detail.cards.Length==4;
   if(GUI.Button(new Rect(350,495,160,42),"上一张",button)){card=(card+3)%4;scroll=Vector2.zero;}if(GUI.Button(new Rect(520,495,160,42),"下一张",button)){card=(card+1)%4;scroll=Vector2.zero;}
   GUI.enabled=!busy&&detail!=null&&detail.unlocked&&detail.story_available;if(GUI.Button(new Rect(695,495,330,42),detail!=null&&detail.read?"类别说明已确认":"确认已阅读类别说明",button))StartCoroutine(Confirm());GUI.enabled=true;
   var h=spirits?.items!=null&&spirits.items.Length>0?spirits.items[0]:null;GUI.Label(new Rect(85,545,920,48),h==null?"英灵状态待读取":"关羽 · "+(h.unlocked?"已解锁（仅收藏故事）":"未解锁：需 E005 开放、正式带出 C006、阅读确认")+"；无战斗加成。",label);
   GUI.Label(new Rect(85,600,690,40),status,label);if(GUI.Button(new Rect(825,600,200,40),"跳过 / 返回大厅",button))Destroy(gameObject);
   GUI.matrix=matrix;GUI.skin.font=old;
  }
  static void Nine(Rect r,Texture2D t){if(!t)return;float[] x={r.x,r.x+70,r.xMax-70,r.xMax},y={r.y,r.y+70,r.yMax-70,r.yMax};float[] u={0,300f/t.width,1-320f/t.width,1},v={1,1-240f/t.height,220f/t.height,0};for(int a=0;a<3;a++)for(int b=0;b<3;b++)GUI.DrawTextureWithTexCoords(new Rect(x[a],y[b],x[a+1]-x[a],y[b+1]-y[b]),t,new Rect(u[a],v[b+1],u[a+1]-u[a],v[b]-v[b+1]),true);}
  IEnumerator Fetch(string path,string body,Action<long,string> done){string url;if(!ServiceEndpoint.TryUrl(path,out url)){done(0,null);yield break;}using(var r=new UnityWebRequest(url,body==null?"GET":"POST")){request=r;r.timeout=8;r.downloadHandler=new DownloadHandlerBuffer();if(body!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.SetRequestHeader("Content-Type","application/json");}yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);request=null;done(r.responseCode,r.downloadHandler.text);}}
  IEnumerator Load(){if(busy)yield break;busy=true;catalog=null;yield return Fetch("/v1/profile/codex",null,(c,b)=>{try{if(c==200)catalog=JsonUtility.FromJson<CatalogReply>(b).data;}catch{}});busy=false;if(catalog?.items==null){status="读取失败，请重试。";yield break;}SelectFirst();}
  void SelectFirst(){detail=null;for(int i=0;i<(catalog?.items?.Length??0);i++)if(category=="全部"||catalog.items[i].category==category){index=i;StartCoroutine(Read());return;}status="暂无此类条目。";}
  IEnumerator Read(){if(busy||catalog?.items==null)yield break;busy=true;detail=null;card=0;scroll=Vector2.zero;yield return Fetch("/v1/content/codex/"+catalog.items[index].entry_id,null,(c,b)=>{try{if(c==200)detail=JsonUtility.FromJson<Reply>(b).data;}catch{}});yield return ReadSpirits();status=detail==null?"读取失败，请重试。":"故事卡可随时回看；未配置视频，不影响阅读和奖励。";busy=false;}
  IEnumerator ReadSpirits(){spirits=null;yield return Fetch("/v1/profile/spirits",null,(c,b)=>{try{if(c==200)spirits=JsonUtility.FromJson<SpiritReply>(b).data;}catch{}});}
  IEnumerator Confirm(){if(busy||detail==null)yield break;busy=true;long code=0;yield return Fetch("/v1/profile/codex/"+detail.entry_id+"/ack",JsonUtility.ToJson(new Ack{content_version=detail.content_version}),(c,b)=>code=c);if(code==200)detail.read=true;yield return ReadSpirits();status=code==200?"阅读确认已保存。":"确认失败，可能版本或解锁状态已变化，请刷新。";busy=false;}
 }
}
