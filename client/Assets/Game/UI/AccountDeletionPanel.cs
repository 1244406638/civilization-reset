using System;using System.Collections;using System.Text;using UnityEngine;using UnityEngine.Networking;using UnityEngine.UI;
namespace CivilizationReset {
 public sealed class AccountDeletionPanel:MonoBehaviour {
  [Serializable] public sealed class Policy {public string version,privacy_text;}
  [Serializable] public sealed class RequestState {public string request_id,status;public Policy policy;public double eligible_at,withdraw_until;}
  [Serializable] public sealed class State {public bool available,can_withdraw;public Policy policy;public RequestState request;}
  [Serializable] sealed class Envelope {public State data;}
  [Serializable] sealed class Submission {public string policy_version;public bool confirmed=true;}
  MonoBehaviour owner;string token,status="正在读取…";bool busy,confirmed;State state;Vector2 scroll;Font font;UnityWebRequest request;
  public static void Open(MonoBehaviour owner,string token){if(FindObjectOfType<AccountDeletionPanel>())return;var p=new GameObject("Deletion request").AddComponent<AccountDeletionPanel>();p.owner=owner;p.token=token;p.StartCoroutine(p.Refresh());}
  void Awake(){font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");var root=new GameObject("Input shield",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));root.transform.SetParent(transform);root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=108;var r=new GameObject("Shade",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();r.SetParent(root.transform,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.GetComponent<Image>().color=new Color(.02f,.08f,.15f,.98f);}
  void Update(){if(!owner||!owner.isActiveAndEnabled||Input.GetKeyDown(KeyCode.Escape))Destroy(gameObject);}
  void OnDestroy(){if(request!=null)request.Abort();}
  Texture2D actionArt,panelArt;
  void DrawPlate(float w,float h){
   if(!panelArt)panelArt=Content.ContentAssets.Load<Texture2D>("UI06/panel_celestial");
   float[] x={0,38,w-38,w},y={0,38,h-38,h},u={0,300f/panelArt.width,1-320f/panelArt.width,1},v={1,1-240f/panelArt.height,220f/panelArt.height,0};
   for(int row=0;row<3;row++)for(int col=0;col<3;col++)GUI.DrawTextureWithTexCoords(new Rect(x[col],y[row],x[col+1]-x[col],y[row+1]-y[row]),panelArt,new Rect(u[col],v[row+1],u[col+1]-u[col],v[row]-v[row+1]),true);
  }
  bool ArtButton(Rect rect,string caption,GUIStyle style){var old=GUI.color;GUI.color=GUI.enabled?Color.white:new Color(1,1,1,.5f);GUI.DrawTexture(rect,actionArt,ScaleMode.StretchToFill,true);GUI.color=old;return GUI.Button(rect,caption,style);}
  void OnGUI(){
   if(!actionArt)actionArt=Content.ContentAssets.Load<Texture2D>("UI06/btn_secondary_normal");
   var oldFont=GUI.skin.font;GUI.skin.font=font;GUI.depth=-501;var matrix=GUI.matrix;var safe=Screen.safeArea;
   float scale=Mathf.Min(1,Mathf.Min(safe.width/600f,safe.height/340f));float w=Mathf.Min(1000,safe.width/scale-16),h=Mathf.Min(700,safe.height/scale-16);
   GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x+(safe.width-w*scale)/2,Screen.height-safe.yMax+(safe.height-h*scale)/2),Quaternion.identity,Vector3.one*scale);
   DrawPlate(w,h);
   var ink=new Color(.06f,.2f,.34f);var label=new GUIStyle(GUI.skin.label){fontSize=18,wordWrap=true,richText=false};label.normal.textColor=ink;
   var button=new GUIStyle(GUIStyle.none){font=font,fontSize=17,alignment=TextAnchor.MiddleCenter,wordWrap=true};button.normal.textColor=ink;button.hover.textColor=ink;button.active.textColor=ink;
   GUI.Label(new Rect(40,18,w-80,34),"账号删除申请与状态",new GUIStyle(label){fontSize=24,alignment=TextAnchor.MiddleCenter});
   float contentWidth=w-80;float scrollHeight=Mathf.Max(60,h-230);
   string intro=state?.request?.status=="requested"?"申请已记录，尚未执行删除。请阅读本次申请的政策快照。":state?.request?.status=="cancelled"?"申请已撤回，账号档案保留。":"退出登录不会删除档案；删除申请是独立操作。";
   string text=state?.request?.status=="requested"?state.request.policy?.privacy_text:state?.policy?.privacy_text;text=intro+"\n\n"+(text??"删除政策待配置：当前不能提交申请。不会自行设定冷静期、删除范围或必要保留期限。");
   float textHeight=Mathf.Max(scrollHeight,label.CalcHeight(new GUIContent(text),contentWidth-24));scroll=GUI.BeginScrollView(new Rect(40,60,contentWidth,scrollHeight),scroll,new Rect(0,0,contentWidth-24,textHeight));GUI.Label(new Rect(0,0,contentWidth-24,textHeight),text,label);GUI.EndScrollView();
   GUI.enabled=!busy&&state!=null&&state.available&&state.request?.status!="requested";var toggle=new GUIStyle(GUI.skin.toggle){fontSize=17,wordWrap=true,richText=false};toggle.normal.textColor=toggle.onNormal.textColor=ink;
   confirmed=GUI.Toggle(new Rect(40,h-164,contentWidth,40),confirmed," 我已阅读并确认当前政策及删除影响",toggle);GUI.enabled=GUI.enabled&&confirmed;
   float bw=(contentWidth-16)/3;if(ArtButton(new Rect(40,h-122,bw,44),"提交删除申请",button))StartCoroutine(Mutate("POST"));GUI.enabled=!busy&&state!=null&&state.can_withdraw;
   if(ArtButton(new Rect(48+bw,h-122,bw,44),"撤回申请",button))StartCoroutine(Mutate("DELETE"));GUI.enabled=!busy;if(ArtButton(new Rect(56+bw*2,h-122,bw,44),"刷新状态",button))StartCoroutine(Refresh());GUI.enabled=true;
   GUI.Label(new Rect(40,h-68,contentWidth*.55f,48),status,label);if(ArtButton(new Rect(w-40-contentWidth*.4f,h-68,contentWidth*.4f,44),"返回大厅",button))Destroy(gameObject);
   GUI.matrix=matrix;GUI.skin.font=oldFont;
  }
  IEnumerator Fetch(string method,string body,Action<long,string> done){string url;if(!ServiceEndpoint.TryUrl("/v1/account/deletion-request",out url)){done(0,null);yield break;}using(var r=new UnityWebRequest(url,method)){request=r;r.timeout=8;r.redirectLimit=0;r.downloadHandler=new DownloadHandlerBuffer();if(body!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.SetRequestHeader("Content-Type","application/json");}yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);request=null;done(r.responseCode,r.downloadHandler.text);}}
  IEnumerator Refresh(){if(busy)yield break;busy=true;state=null;confirmed=false;yield return Fetch("GET",null,(c,b)=>{try{if(c==200)state=JsonUtility.FromJson<Envelope>(b).data;}catch{}});status=state==null?"读取失败，请重试。":state.available?"政策版本："+state.policy.version:"政策待配置；已有申请仍可查询。";busy=false;}
  IEnumerator Mutate(string method){if(busy||state==null)yield break;busy=true;long code=0;yield return Fetch(method,method=="POST"?JsonUtility.ToJson(new Submission{policy_version=state.policy.version}):"{}",(c,b)=>code=c);busy=false;yield return Refresh();status=code==200?method=="POST"?"申请已记录。当前未执行实际删除。":"申请已撤回。":"结果未确认或政策已变化，请核对最新状态。";}
 }
}
