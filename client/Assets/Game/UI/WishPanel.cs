using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset {
 public sealed class WishPanel:MonoBehaviour {
  [Serializable] sealed class Payload {public string text,category;}
  [Serializable] sealed class Data {public string wish_id,status;public int remaining_today;}
  [Serializable] sealed class Reply {public Data data;}
  MonoBehaviour owner;string token,draft="",status="草稿仅保存于本机；每日最多3条，不会直接发放奖励。",key,body;int category;bool busy;UnityWebRequest request;Font font;Texture2D art,panel;Vector2 scroll;WishDraftStore store;bool storageBlocked;string savedDraft;int savedCategory;float nextSave;
  static readonly string[] Categories={"exhibit","story","item","npc","experience"},Names={"展区","故事","道具","NPC","玩法感受"};
  public static void Open(MonoBehaviour owner,string token){if(FindObjectOfType<WishPanel>())return;var p=new GameObject("Player wishes").AddComponent<WishPanel>();p.owner=owner;p.token=token;p.RestoreDraft();}
  void Awake(){font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");art=Content.ContentAssets.Load<Texture2D>("UI06/btn_secondary_normal");panel=Content.ContentAssets.Load<Texture2D>("UI06/panel_celestial");var root=new GameObject("Input shield",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));root.transform.SetParent(transform);root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=108;var r=new GameObject("Shade",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();r.SetParent(root.transform,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.GetComponent<Image>().color=new Color(.02f,.08f,.15f,.97f);}
  public static int Length(string value){int count=0;value=value??"";for(int i=0;i<value.Length;i++,count++)if(char.IsHighSurrogate(value[i])&&i+1<value.Length&&char.IsLowSurrogate(value[i+1]))i++;return count;}
  void RestoreDraft(){string url;var account=DevelopmentIdentity.AccountId;if(string.IsNullOrEmpty(account)||!ServiceEndpoint.TryUrl("/v1/wishes",out url)){storageBlocked=true;status="账号或服务地址未恢复，暂不能保存和提交。";return;}store=new WishDraftStore(Application.persistentDataPath,url+"|"+account);WishDraftStore.Record r;if(!store.Read(out r)){storageBlocked=true;status="本地愿望记录损坏，已停止提交并保留原记录。";return;}if(r!=null){draft=r.draft;category=r.category;key=r.key;status=string.IsNullOrEmpty(key)?"已恢复本机草稿。":"有尚未确认的提交；正文已锁定，请重试原请求。";}savedDraft=draft;savedCategory=category;}
  bool SaveDraft(){if(storageBlocked||store==null)return false;if(!store.Save(draft,category,key)){status="本地保存失败，未发起新的提交。请检查存储后重试。";return false;}savedDraft=draft;savedCategory=category;return true;}
  void Update(){if(!busy&&!storageBlocked&&store!=null&&Time.realtimeSinceStartup>=nextSave){nextSave=Time.realtimeSinceStartup+1;if(draft!=savedDraft||category!=savedCategory)SaveDraft();}if(!owner||!owner.isActiveAndEnabled||Input.GetKeyDown(KeyCode.Escape))Destroy(gameObject);}
  void OnDestroy(){if(request!=null)request.Abort();if(store!=null&&!storageBlocked&&(draft!=savedDraft||category!=savedCategory))SaveDraft();}
  public static bool ValidDraft(string value,int selected){
   if(selected<0||selected>=Categories.Length)return false;value=(value??"").Trim();if(Length(value)<1||Length(value)>100)return false;
   for(int i=0;i<value.Length;i++){if(value[i]<32)return false;if(char.IsHighSurrogate(value[i])){if(i+1>=value.Length||!char.IsLowSurrogate(value[i+1]))return false;i++;}else if(char.IsLowSurrogate(value[i]))return false;}return true;
  }
  void OnGUI(){
   var previous=GUI.skin.font;var matrix=GUI.matrix;bool enabled=GUI.enabled;int depth=GUI.depth;
   try{
    GUI.skin.font=font;GUI.depth=-501;var safe=Screen.safeArea;float scale=Mathf.Max(1,Mathf.Min(safe.width/1280f,safe.height/720f));GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,Vector3.one*scale);
    float w=safe.width/scale,h=safe.height/scale;bool compact=w<900;var box=new Rect(Mathf.Max(8,(w-1000)/2),8,Mathf.Min(w-16,1000),h-16);Nine(box);
    var ink=new Color(.06f,.2f,.34f);int size=SettingsRuntime.LargeText?22:compact?16:21;
    var label=new GUIStyle(GUI.skin.label){font=font,fontSize=size,fixedHeight=0,wordWrap=true,richText=false,normal={textColor=ink},hover={textColor=ink},active={textColor=ink},focused={textColor=ink}};
    var button=new GUIStyle(GUI.skin.button){font=font,fontSize=SettingsRuntime.LargeText?22:18,wordWrap=true,padding=new RectOffset(14,14,3,3),normal={background=art,textColor=ink},hover={background=art,textColor=ink},active={background=art,textColor=ink}};
    GUI.Label(new Rect(box.x+40,box.y+25,box.width-80,36),"玩家愿望",new GUIStyle(label){fontSize=26,alignment=TextAnchor.MiddleCenter});
    var area=new Rect(box.x+36,box.y+70,box.width-72,box.height-162);GUILayout.BeginArea(area);scroll=GUILayout.BeginScrollView(scroll,false,false);
    string intro="希望下次探索遇见什么？原文不会自动公开给其他玩家。";GUILayout.Label(intro,label,GUILayout.Height(label.CalcHeight(new GUIContent(intro),area.width-24)+8));
    GUI.enabled=!busy&&!storageBlocked&&string.IsNullOrEmpty(key);for(int i=0;i<5;i++){if(i%2==0)GUILayout.BeginHorizontal();if(GUILayout.Button(Names[i]+(category==i?" ✓":""),button,GUILayout.Height(40)))category=i;if(i%2==1||i==4)GUILayout.EndHorizontal();}
    GUILayout.Space(8);draft=GUILayout.TextArea(draft,new GUIStyle(GUI.skin.textArea){font=font,fontSize=size,fixedHeight=0,wordWrap=true,richText=false},GUILayout.MinHeight(100));
    GUI.enabled=true;GUILayout.Label(Length(draft.Trim())+" / 100 字符 · 请勿输入换行或控制字符",label,GUILayout.Height(label.CalcHeight(new GUIContent("100 / 100 字符 · 请勿输入换行或控制字符"),area.width-24)+8));
    GUILayout.Label(status,label,GUILayout.Height(label.CalcHeight(new GUIContent(status),area.width-24)+8));GUILayout.Space(8);GUILayout.EndScrollView();GUILayout.EndArea();
    GUI.enabled=!busy&&!storageBlocked&&ValidDraft(draft,category);if(GUI.Button(new Rect(box.center.x-240,box.yMax-78,230,40),busy?"正在提交…":"提交 / 重试",button))StartCoroutine(Submit());
    GUI.enabled=true;if(GUI.Button(new Rect(box.center.x+10,box.yMax-78,230,40),"返回大厅",button))Destroy(gameObject);
   }finally{GUI.matrix=matrix;GUI.skin.font=previous;GUI.enabled=enabled;GUI.depth=depth;}
  }
  void Nine(Rect r){if(!panel)return;float border=Mathf.Min(70,r.height/5);float[] x={r.x,r.x+border,r.xMax-border,r.xMax},y={r.y,r.y+border,r.yMax-border,r.yMax};float[] u={0,300f/panel.width,1-320f/panel.width,1},v={1,1-240f/panel.height,220f/panel.height,0};for(int a=0;a<3;a++)for(int b=0;b<3;b++)GUI.DrawTextureWithTexCoords(new Rect(x[a],y[b],x[a+1]-x[a],y[b+1]-y[b]),panel,new Rect(u[a],v[b+1],u[a+1]-u[a],v[b]-v[b+1]),true);}
  IEnumerator Submit(){if(busy||storageBlocked)yield break;if(!ValidDraft(draft,category)){status="请输入1—100个字符，不能包含换行或控制字符。";yield break;}string next=JsonUtility.ToJson(new Payload{text=draft.Trim(),category=Categories[category]});if(string.IsNullOrEmpty(key))key=Guid.NewGuid().ToString("N");body=next;if(!SaveDraft())yield break;string url;if(!ServiceEndpoint.TryUrl("/v1/wishes",out url)){status="服务地址不可用，草稿已保留。";yield break;}busy=true;status="正在提交…";
   using(var r=new UnityWebRequest(url,"POST")){request=r;r.timeout=8;r.redirectLimit=0;r.downloadHandler=new DownloadHandlerBuffer();r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.SetRequestHeader("Content-Type","application/json");r.SetRequestHeader("Idempotency-Key",key);yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);Reply reply=null;try{if(r.responseCode==200)reply=JsonUtility.FromJson<Reply>(r.downloadHandler.text);}catch{}
    if(reply?.data!=null&&!string.IsNullOrEmpty(reply.data.wish_id)){if(store.Clear()){status="已收到，今日还可提交 "+reply.data.remaining_today+" 条。";draft="";savedDraft="";body=null;key=null;}else status="已收到，但本地记录清理失败；重试原请求不会重复计数。";}else status=r.responseCode==429?"今日已提交3条，明天再来。":r.responseCode==400?"内容格式不符合要求，请检查字符和长度。":"提交未确认，草稿已保留；重试不会重复计数。";if(r.responseCode==400||r.responseCode==429){if(store.Clear()){key=null;body=null;SaveDraft();}}request=null;}
   busy=false;
  }
 }
}
