using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset {
 public sealed class WardrobePanel:MonoBehaviour {
  [Serializable] public sealed class Item {public string offer_id,item_id,name,slot,price,asset_id;public int offer_version;public bool owned;}
  [Serializable] public sealed class Slots {public string head,outfit,back;}
  [Serializable] public sealed class Appearance {public string player_id,display_name,base_avatar_id;public int revision;public Slots slots;public string[] entitlements;public Item[] owned_items;}
  [Serializable] public sealed class Shop {public string player_id,display_name,collection_coin,scope;public Item[] items;public int next_cursor;}
  [Serializable] sealed class AReply {public Appearance data;}
  [Serializable] sealed class SReply {public Shop data;}
  [Serializable] sealed class Error {public string code;}
  [Serializable] sealed class Save {public Slots slots;public int expected_revision;}
  [Serializable] sealed class Purchase {public string offer_id;public int offer_version;}
  MonoBehaviour owner;string token,selection="local-initial",status="正在读取…",mode="待机",category="outfit";bool busy;int frozenFrame,cursor;Vector2 scroll;
  public Appearance appearance;public Shop shop;
  readonly CosmeticArt art=new CosmeticArt();readonly BossAnimation animation=new BossAnimation(()=>Time.realtimeSinceStartup);
  UnityWebRequest request;Texture2D background,buttonTexture;Font font;Action<string> saved;GameObject blocker;
  public static WardrobePanel Open(MonoBehaviour owner,string token,Action<string> saved){var old=FindObjectOfType<WardrobePanel>();if(old)return old;var p=new GameObject("Wardrobe").AddComponent<WardrobePanel>();p.owner=owner;p.token=token;p.saved=saved;p.StartCoroutine(p.Refresh());return p;}
  void Awake(){buttonTexture=Content.ContentAssets.Load<Texture2D>("UI06/btn_secondary_normal");font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");background=Content.ContentAssets.Load<Texture2D>("UI06/panel_celestial");
   blocker=new GameObject("Wardrobe input shield",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.GraphicRaycaster));blocker.transform.SetParent(transform);var canvas=blocker.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=108;var r=new GameObject("Shield",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();r.SetParent(blocker.transform,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.GetComponent<Image>().color=new Color(0,0,0,.55f);}
  public static bool CanAfford(string balance,string price){decimal b,p;return decimal.TryParse(balance,out b)&&decimal.TryParse(price,out p)&&b>=0&&p>=0&&decimal.Truncate(b)==b&&decimal.Truncate(p)==p&&b>=p;}
  public static string SaveRequest(Appearance current,string outfit){
   // Unity JsonUtility writes null strings as empty strings; optional slots must
   // remain JSON null so the server does not treat them as unowned item IDs.
   return JsonUtility.ToJson(new Save{slots=new Slots{head=current.slots.head,outfit=outfit,back=current.slots.back},expected_revision=current.revision})
    .Replace("\"head\":\"\"","\"head\":null").Replace("\"back\":\"\"","\"back\":null");
  }
  bool Owned(string id){return appearance?.entitlements!=null&&Array.IndexOf(appearance.entitlements,id)>=0;}
  float modeStarted;
  int Frame(){return mode=="移动"?PlayerAnimation.WalkFrame(Time.realtimeSinceStartup-modeStarted):mode=="攻击"?3+(int)((Time.realtimeSinceStartup-modeStarted)*3)%2:mode=="石化"?frozenFrame:0;}
  void Mode(string value){if(value=="石化")frozenFrame=Frame();mode=value;modeStarted=Time.realtimeSinceStartup;}
  void Update(){if(!owner||!owner.isActiveAndEnabled){Destroy(gameObject);return;}if(Input.GetKeyDown(KeyCode.Escape))Destroy(gameObject);}
  void OnGUI(){GUI.depth=-500;var previous=GUI.skin.font;GUI.skin.font=font;float scale=Mathf.Min(Screen.width/1100f,Screen.height/700f);var matrix=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1100*scale)/2,(Screen.height-700*scale)/2,0),Quaternion.identity,Vector3.one*scale);
   Nine(new Rect(20,20,1060,660),background);
   var label=new GUIStyle(GUI.skin.label){fontSize=22,wordWrap=true,normal={textColor=new Color(.06f,.2f,.34f)}};
   var small=new GUIStyle(label){fontSize=18};var title=new GUIStyle(label){fontSize=30,alignment=TextAnchor.MiddleCenter};var button=new GUIStyle(GUI.skin.button){fontSize=21,padding=new RectOffset(8,8,4,4),normal={background=buttonTexture,textColor=new Color(.06f,.2f,.34f)},hover={background=buttonTexture,textColor=new Color(.06f,.2f,.34f)},active={background=buttonTexture,textColor=new Color(.06f,.2f,.34f)}};
   GUI.Label(new Rect(100,65,900,40),"角色装扮 · 外观商店",title);
   GUI.Label(new Rect(90,100,650,32),(shop?.display_name??appearance?.display_name??"角色")+"  UID："+(appearance?.player_id??"—"),small);
   GUI.Label(new Rect(770,100,240,32),(shop?.scope=="development"?"测试收藏币：":"收藏币：")+(shop?.collection_coin??"—"),label);
   string key=appearance?.base_avatar_id=="appearance_male_01"?"M001":"F001";int frame=Frame();var oldColor=GUI.color;GUI.color=mode=="石化"?new Color(.52f,.59f,.65f):Color.white;if(CosmeticArt.Known(selection))art.Draw(selection,key=="M001",frame,false,new Vector2(260,460),285,mode=="石化");else animation.DrawFrame(key,frame,false,new Vector2(260,460),285,mode=="石化");GUI.color=oldColor;
   for(int i=0;i<4;i++){string m=new[]{"待机","移动","攻击","石化"}[i];if(GUI.Button(new Rect(80+i*85,475,80,40),m,button))Mode(m);}
   art.Sheet(new Rect(90,525,320,74),selection);GUI.Label(new Rect(90,603,325,24),"正 / 侧 / 背设计 · 共用动作挂点",small);
   GUI.enabled=!busy;for(int i=0;i<3;i++){string c=new[]{"head","outfit","back"}[i];if(GUI.Button(new Rect(470+i*175,145,165,42),new[]{"头部","服装","背部"}[i]+(category==c?" ✓":""),button)){category=c;scroll=Vector2.zero;}}
   var items=new List<Item>();if(category=="outfit")items.Add(new Item{item_id="local-initial",name="初始旅装",slot="outfit",owned=true});
   foreach(var item in shop?.items??new Item[0])if(item.slot==category)items.Add(item);
   foreach(var item in appearance?.owned_items??new Item[0])if(item.slot==category&&!items.Exists(x=>x.item_id==item.item_id))items.Add(item);
   scroll=GUI.BeginScrollView(new Rect(470,200,535,282),scroll,new Rect(0,0,510,Mathf.Max(270,items.Count*82)));
   if(items.Count==0)GUI.Label(new Rect(10,20,480,80),"此分类暂无已发布装扮。",label);
   for(int i=0;i<items.Count;i++){var item=items[i];GUI.Label(new Rect(4,i*82,310,36),item.name+(appearance==null?" · 资料待恢复":Owned(item.item_id)?" · 已拥有":string.IsNullOrEmpty(item.price)?" · 未上架":" · "+item.price+"币"),label);if(GUI.Button(new Rect(330,i*82,155,56),selection==item.item_id?"预览中":"预览",button)){selection=item.item_id;status=Owned(selection)?"预览不会自动保存。":CanAfford(shop?.collection_coin,item.price)?"未拥有外观仅供预览。":"当前余额不足或未知，可预览但不能购买。";}}
   GUI.EndScrollView();if(cursor>0&&GUI.Button(new Rect(470,488,160,36),"上一页",button)){cursor=Math.Max(0,cursor-20);StartCoroutine(Refresh());}if(shop!=null&&shop.next_cursor>0&&GUI.Button(new Rect(645,488,160,36),"下一页",button)){cursor=shop.next_cursor;StartCoroutine(Refresh());}
   var selected=items.Find(i=>i.item_id==selection);bool owned=Owned(selection);GUI.enabled=!busy&&appearance!=null&&owned;
   if(GUI.Button(new Rect(470,536,170,48),"保存装扮",button))StartCoroutine(Mutate("/v1/profile/appearance","PUT",SaveRequest(appearance,selection)));
   GUI.enabled=!busy&&!owned&&selected!=null&&!string.IsNullOrEmpty(selected.offer_id)&&CanAfford(shop?.collection_coin,selected.price);
   if(GUI.Button(new Rect(650,536,170,48),"购买预览外观",button))StartCoroutine(Mutate("/v1/shop/purchases","POST",JsonUtility.ToJson(new Purchase{offer_id=selected.offer_id,offer_version=selected.offer_version})));
   GUI.enabled=!busy;if(GUI.Button(new Rect(830,536,175,48),"刷新资料",button))StartCoroutine(Refresh());GUI.enabled=true;
   GUI.Label(new Rect(470,587,535,44),status,small);if(GUI.Button(new Rect(410,632,280,36),"返回大厅",button))Destroy(gameObject);
   GUI.matrix=matrix;GUI.skin.font=previous;
  }
  static void Nine(Rect r,Texture2D t){if(!t)return;float[] x={r.x,r.x+70,r.xMax-70,r.xMax},y={r.y,r.y+70,r.yMax-70,r.yMax};float[] u={0,300f/t.width,1-320f/t.width,1},v={1,1-240f/t.height,220f/t.height,0};for(int a=0;a<3;a++)for(int b=0;b<3;b++)GUI.DrawTextureWithTexCoords(new Rect(x[a],y[b],x[a+1]-x[a],y[b+1]-y[b]),t,new Rect(u[a],v[b+1],u[a+1]-u[a],v[b]-v[b+1]),true);}
  IEnumerator Fetch(string path,string method,string body,Action<long,string> done){string url;if(!ServiceEndpoint.TryUrl(path,out url)){done(0,null);yield break;}using(var r=new UnityWebRequest(url,method)){request=r;r.downloadHandler=new DownloadHandlerBuffer();r.timeout=8;if(body!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.SetRequestHeader("Content-Type","application/json");}yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);request=null;done(r.responseCode,r.downloadHandler.text);}}
  IEnumerator Refresh(){if(busy)yield break;busy=true;status="正在读取装扮和余额…";yield return Read();busy=false;}
  IEnumerator Read(){Appearance next=null;Shop offers=null;yield return Fetch("/v1/profile/appearance","GET",null,(code,body)=>{try{if(code==200)next=JsonUtility.FromJson<AReply>(body).data;}catch{}});yield return Fetch("/v1/shop/offers?cursor="+cursor+"&limit=20","GET",null,(code,body)=>{try{if(code==200)offers=JsonUtility.FromJson<SReply>(body).data;}catch{}});
   appearance=next!=null&&next.slots!=null&&next.entitlements!=null&&next.revision>0?next:null;shop=offers!=null&&offers.items!=null&&appearance!=null&&offers.player_id==appearance.player_id?offers:null;
   if(appearance!=null){selection=appearance.slots.outfit;saved?.Invoke(selection);}status=appearance==null||shop==null?"读取不完整，请刷新。余额未知时不能购买。":"仅改变外观；保存用于大厅和下一局，本局外观保持不变。";
  }
  IEnumerator Mutate(string path,string method,string body){if(busy)yield break;busy=true;status="正在提交，请勿重复操作…";long code=0;string error=null;yield return Fetch(path,method,body,(c,b)=>{code=c;try{error=JsonUtility.FromJson<Error>(b).code;}catch{}});yield return Read();status=code==200&&(appearance==null||shop==null)?"请求已成功，但资料刷新失败，请刷新核对权益和余额。":code==200?(method=="PUT"?"装扮已保存。":"购买成功，外观已拥有；选择后保存即可装备。"):error=="INSUFFICIENT_BALANCE"?"收藏币不足。":error=="ALREADY_OWNED"?"已拥有该外观，未重复扣款。":error=="OFFER_CHANGED"?"商品价格或版本已变化，请重新查看。":error=="APPEARANCE_INCOMPATIBLE"?"未拥有或不兼容，不能装备。":error=="REVISION_CONFLICT"?"装扮已变化，已重新读取。":"操作结果未确认，请刷新核对权益和余额。";busy=false;}
  void OnDestroy(){if(request!=null)request.Abort();}
 }
}
