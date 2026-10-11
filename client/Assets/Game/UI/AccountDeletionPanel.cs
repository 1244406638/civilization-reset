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
  void OnGUI(){var f=GUI.skin.font;GUI.skin.font=font;GUI.depth=-501;var m=GUI.matrix;float s=Mathf.Min(Screen.width/1000f,Screen.height/700f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1000*s)/2,(Screen.height-700*s)/2),Quaternion.identity,Vector3.one*s);var label=new GUIStyle(GUI.skin.label){fontSize=22,wordWrap=true};var button=new GUIStyle(GUI.skin.button){fontSize=21};
   GUI.Label(new Rect(60,35,880,42),"账号删除申请与状态",new GUIStyle(label){fontSize=30});GUI.Label(new Rect(60,90,880,65),state?.request?.status=="requested"?"申请已记录，尚未执行删除。请阅读本次申请的政策快照。":state?.request?.status=="cancelled"?"申请已撤回，账号档案保留。":"退出登录不会删除档案；删除申请是独立操作。",label);
   string text=state?.request?.status=="requested"?state.request.policy?.privacy_text:state?.policy?.privacy_text;text=text??"删除政策待配置：当前不能提交申请。不会自行设定冷静期、删除范围或必要保留期限。";float height=Mathf.Max(300,label.CalcHeight(new GUIContent(text),840));scroll=GUI.BeginScrollView(new Rect(60,165,880,300),scroll,new Rect(0,0,840,height));GUI.Label(new Rect(0,0,840,height),text,label);GUI.EndScrollView();
   GUI.enabled=!busy&&state!=null&&state.available&&state.request?.status!="requested";confirmed=GUI.Toggle(new Rect(60,480,880,40),confirmed," 我已阅读并确认当前政策及删除影响",new GUIStyle(GUI.skin.toggle){fontSize=22});GUI.enabled=GUI.enabled&&confirmed;
   if(GUI.Button(new Rect(60,540,270,46),"提交删除申请",button))StartCoroutine(Mutate("POST"));GUI.enabled=!busy&&state!=null&&state.can_withdraw;if(GUI.Button(new Rect(355,540,270,46),"撤回申请",button))StartCoroutine(Mutate("DELETE"));GUI.enabled=!busy;if(GUI.Button(new Rect(650,540,290,46),"刷新状态",button))StartCoroutine(Refresh());GUI.enabled=true;
   GUI.Label(new Rect(60,607,580,70),status,label);if(GUI.Button(new Rect(680,620,260,42),"返回大厅",button))Destroy(gameObject);GUI.matrix=m;GUI.skin.font=f;
  }
  IEnumerator Fetch(string method,string body,Action<long,string> done){string url;if(!ServiceEndpoint.TryUrl("/v1/account/deletion-request",out url)){done(0,null);yield break;}using(var r=new UnityWebRequest(url,method)){request=r;r.timeout=8;r.redirectLimit=0;r.downloadHandler=new DownloadHandlerBuffer();if(body!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.SetRequestHeader("Content-Type","application/json");}yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);request=null;done(r.responseCode,r.downloadHandler.text);}}
  IEnumerator Refresh(){if(busy)yield break;busy=true;state=null;confirmed=false;yield return Fetch("GET",null,(c,b)=>{try{if(c==200)state=JsonUtility.FromJson<Envelope>(b).data;}catch{}});status=state==null?"读取失败，请重试。":state.available?"政策版本："+state.policy.version:"政策待配置；已有申请仍可查询。";busy=false;}
  IEnumerator Mutate(string method){if(busy||state==null)yield break;busy=true;long code=0;yield return Fetch(method,method=="POST"?JsonUtility.ToJson(new Submission{policy_version=state.policy.version}):"{}",(c,b)=>code=c);busy=false;yield return Refresh();status=code==200?method=="POST"?"申请已记录。当前未执行实际删除。":"申请已撤回。":"结果未确认或政策已变化，请核对最新状态。";}
 }
}
