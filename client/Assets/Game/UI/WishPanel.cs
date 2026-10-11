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
  MonoBehaviour owner;string token,draft="",status="每账号每日最多3条；愿望不会直接发放奖励。",key,body;int category;bool busy;UnityWebRequest request;Font font;Texture2D art;
  static readonly string[] Categories={"exhibit","story","item","npc","experience"},Names={"展区","故事","道具","NPC","玩法感受"};
  public static void Open(MonoBehaviour owner,string token){if(FindObjectOfType<WishPanel>())return;var p=new GameObject("Player wishes").AddComponent<WishPanel>();p.owner=owner;p.token=token;}
  void Awake(){font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");art=Content.ContentAssets.Load<Texture2D>("UI06/btn_secondary_normal");var root=new GameObject("Input shield",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));root.transform.SetParent(transform);root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=108;var r=new GameObject("Shade",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();r.SetParent(root.transform,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.GetComponent<Image>().color=new Color(.02f,.08f,.15f,.97f);}
  public static int Length(string value){int count=0;for(int i=0;i<value.Length;i++,count++)if(char.IsHighSurrogate(value[i])&&i+1<value.Length&&char.IsLowSurrogate(value[i+1]))i++;return count;}
  void Update(){if(!owner||!owner.isActiveAndEnabled||Input.GetKeyDown(KeyCode.Escape))Destroy(gameObject);}
  void OnDestroy(){if(request!=null)request.Abort();}
  void OnGUI(){var previous=GUI.skin.font;GUI.skin.font=font;GUI.depth=-501;var matrix=GUI.matrix;float s=Mathf.Min(Screen.width/1000f,Screen.height/650f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1000*s)/2,(Screen.height-650*s)/2),Quaternion.identity,Vector3.one*s);var label=new GUIStyle(GUI.skin.label){fontSize=23,wordWrap=true};var button=new GUIStyle(GUI.skin.button){fontSize=21,normal={background=art,textColor=new Color(.06f,.2f,.34f)}};
   GUI.Label(new Rect(70,45,860,45),"玩家愿望",new GUIStyle(label){fontSize=32});GUI.Label(new Rect(70,100,860,65),"希望下次探索遇见什么？原文不会自动公开给其他玩家。",label);
   GUI.enabled=!busy;for(int i=0;i<5;i++)if(GUI.Button(new Rect(70+i*174,180,160,42),Names[i]+(category==i?" ✓":""),button))category=i;
   draft=GUI.TextArea(new Rect(70,245,860,180),draft,new GUIStyle(GUI.skin.textArea){fontSize=24,wordWrap=true});GUI.Label(new Rect(70,435,860,35),Length(draft.Trim())+" / 100 字符",label);
   GUI.enabled=!busy&&Length(draft.Trim())>0&&Length(draft.Trim())<=100;if(GUI.Button(new Rect(70,490,340,48),busy?"正在提交…":"提交愿望",button))StartCoroutine(Submit());GUI.enabled=true;
   if(GUI.Button(new Rect(600,490,330,48),"返回大厅",button))Destroy(gameObject);GUI.Label(new Rect(70,560,860,70),status,label);GUI.matrix=matrix;GUI.skin.font=previous;
  }
  IEnumerator Submit(){if(busy)yield break;string next=JsonUtility.ToJson(new Payload{text=draft.Trim(),category=Categories[category]});if(next!=body){body=next;key=Guid.NewGuid().ToString("N");}string url;if(!ServiceEndpoint.TryUrl("/v1/wishes",out url)){status="服务地址不可用，草稿已保留。";yield break;}busy=true;status="正在提交…";
   using(var r=new UnityWebRequest(url,"POST")){request=r;r.timeout=8;r.redirectLimit=0;r.downloadHandler=new DownloadHandlerBuffer();r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.SetRequestHeader("Content-Type","application/json");r.SetRequestHeader("Idempotency-Key",key);yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);Reply reply=null;try{if(r.responseCode==200)reply=JsonUtility.FromJson<Reply>(r.downloadHandler.text);}catch{}
    if(reply?.data!=null&&!string.IsNullOrEmpty(reply.data.wish_id)){status="已收到，今日还可提交 "+reply.data.remaining_today+" 条。";draft="";body=null;key=null;}else status=r.responseCode==429?"今日已提交3条，明天再来。":r.responseCode==400?"内容格式不符合要求，请检查字符和长度。":"提交未确认，草稿已保留；重试不会重复计数。";request=null;}
   busy=false;
  }
 }
}
